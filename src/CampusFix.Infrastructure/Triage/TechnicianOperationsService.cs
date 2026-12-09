using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using CampusFix.Infrastructure.Reporting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CampusFix.Infrastructure.Triage;

public sealed class TechnicianOperationsService(
    CampusFixDbContext db,
    UserManager<CampusFixUser> users,
    TimeProvider clock,
    IOptions<TriageOptions> triageOptions,
    NotificationWriter notifications) : ITechnicianOperationsService
{
    public async Task<IReadOnlyList<WorkQueueItem>> GetAssignedWorkAsync(string technicianId, CancellationToken cancellationToken)
    {
        await EnsureTechnicianAsync(technicianId);
        var issues = await LoadIssues(db.MaintenanceIssues.AsNoTracking()
                .Where(issue => issue.CurrentAssigneeId == technicianId))
            .ToListAsync(cancellationToken);
        string assigneeName = await GetUserNameAsync(technicianId, cancellationToken);
        return issues.Select(issue => ToQueueItem(issue, assigneeName))
            .OrderByDescending(item => item.AssignedAtUtc).ThenByDescending(item => item.IssueId).ToArray();
    }

    public async Task<WorkIssueDetails?> GetAssignedIssueAsync(long issueId, string technicianId, CancellationToken cancellationToken)
    {
        await EnsureTechnicianAsync(technicianId);
        var issue = await LoadIssue(db.MaintenanceIssues.AsNoTracking()
                .Where(item => item.Id == issueId && item.CurrentAssigneeId == technicianId))
            .SingleOrDefaultAsync(cancellationToken);
        return issue is null ? null : await ToDetailsAsync(issue, cancellationToken);
    }

    public async Task<IReadOnlyList<WorkQueueItem>> GetBlockedWorkAsync(CancellationToken cancellationToken)
    {
        var issues = await LoadIssues(db.MaintenanceIssues.AsNoTracking()
                .Where(issue => issue.WorkStatus == MaintenanceWorkStatus.Blocked))
            .OrderByDescending(issue => issue.Id)
            .Take(200)
            .ToListAsync(cancellationToken);
        var names = await ResolveNamesAsync(issues.Select(issue => issue.CurrentAssigneeId ?? ""), cancellationToken);
        return issues.Select(issue => ToQueueItem(issue,
            issue.CurrentAssigneeId is null ? "Unassigned" : names.GetValueOrDefault(issue.CurrentAssigneeId, "Former user")))
            .OrderByDescending(item => item.AssignedAtUtc).ThenByDescending(item => item.IssueId).ToArray();
    }

    public async Task<IReadOnlyList<VerificationQueueItem>> GetVerificationQueueAsync(CancellationToken cancellationToken)
    {
        var issues = await LoadIssue(db.MaintenanceIssues.AsNoTracking()
                .Where(issue => issue.WorkStatus == MaintenanceWorkStatus.PendingVerification))
            .OrderBy(issue => issue.Id)
            .Take(200)
            .ToListAsync(cancellationToken);
        var usersById = await ResolveNamesAsync(issues.SelectMany(issue =>
            issue.CompletionSubmissions.Select(submission => submission.SubmittedByUserId)), cancellationToken);

        return issues.Select(issue =>
            {
                CompletionSubmission? submission = LatestSubmission(issue);
                if (submission is null || submission.Verifications.Count != 0) return null;
                var report = issue.Reports.FirstOrDefault()?.FaultReport;
                return new VerificationQueueItem(
                    issue.Id,
                    submission.Id,
                    issue.Reference,
                    issue.Title,
                    report?.Location.Name ?? "Location not recorded",
                    report?.FaultCategory.Name ?? "Category not recorded",
                    usersById.GetValueOrDefault(submission.SubmittedByUserId, "Former user"),
                    submission.SubmittedAtUtc);
            })
            .Where(item => item is not null)
            .Cast<VerificationQueueItem>()
            .ToArray();
    }

    public async Task<WorkIssueDetails?> GetVerificationDetailsAsync(long issueId, CancellationToken cancellationToken)
    {
        var issue = await LoadIssue(db.MaintenanceIssues.AsNoTracking()
                .Where(item => item.Id == issueId))
            .SingleOrDefaultAsync(cancellationToken);
        return issue is null ? null : await ToDetailsAsync(issue, cancellationToken);
    }

    public Task StartAsync(WorkActivityCommand command, CancellationToken cancellationToken) =>
        MutateAssignedAsync(command.IssueId, command.ActorId, cancellationToken,
            issue => issue.StartWork(command.ActorId, clock.GetUtcNow()));

    public Task RecordProgressAsync(WorkActivityCommand command, CancellationToken cancellationToken) =>
        MutateAssignedAsync(command.IssueId, command.ActorId, cancellationToken,
            issue => issue.RecordProgress(ValidateText(command.Details, "Progress update", 5, 2000), command.ActorId, clock.GetUtcNow()));

    public Task BlockAsync(WorkActivityCommand command, CancellationToken cancellationToken) =>
        MutateAssignedAsync(command.IssueId, command.ActorId, cancellationToken,
            issue => issue.BlockWork(ValidateText(command.Details, "Blocker reason", 5, 2000), command.ActorId, clock.GetUtcNow()));

    public Task ResumeAsync(WorkActivityCommand command, CancellationToken cancellationToken) =>
        MutateAssignedAsync(command.IssueId, command.ActorId, cancellationToken,
            issue => issue.ResumeWork(ValidateText(command.Details, "Resume update", 5, 2000), command.ActorId, clock.GetUtcNow()));

    public async Task SubmitCompletionAsync(CompleteWorkCommand command, CancellationToken cancellationToken)
    {
        var issue = await LoadAssignedForUpdateAsync(command.IssueId, command.ActorId, cancellationToken);
        string workPerformed = ValidateText(command.WorkPerformed, "Work performed", 5, 2000);
        string description = ValidateText(command.Description, "Completion description", 10, 2000);
        string notes = ValidateOptionalText(command.Notes, "Completion notes", 2000);
        issue.SubmitCompletion(workPerformed, description, notes, command.ActorId, clock.GetUtcNow());
        notifications.Add(issue.CurrentAssigneeId, "VerificationPending", "Work submitted for verification", $"Maintenance issue {issue.Reference} is awaiting review.", issueId: issue.Id);
        await notifications.ReportOwnersForIssueAsync(issue.Id, "WorkStatus", "Maintenance work update", $"Work for maintenance issue {issue.Reference} was submitted for verification.", cancellationToken);
        await notifications.ReviewersAsync("VerificationPending", "Work awaiting verification", $"Maintenance issue {issue.Reference} is awaiting verification.", issue.Id, cancellationToken);
        await SaveAsync(cancellationToken);
    }

    public async Task VerifyAsync(VerifyWorkCommand command, CancellationToken cancellationToken)
    {
        await EnsureVerifierAsync(command.VerifierId);
        string comments = command.Outcome == CompletionVerificationOutcome.ReturnedForWork
            ? ValidateText(command.Comments, "Return reason", 5, 2000)
            : ValidateOptionalText(command.Comments, "Verifier comments", 2000);
        var issue = await LoadForUpdateAsync(command.IssueId, cancellationToken);
        var submission = LatestSubmission(issue);
        if (submission is null || submission.Id != command.CompletionId || submission.Verifications.Count != 0)
        {
            throw new WorkWorkflowException("The completion is no longer awaiting verification.");
        }

        try
        {
            issue.VerifyCompletion(submission, command.Outcome, comments, command.VerifierId, clock.GetUtcNow());
        }
        catch (InvalidOperationException exception)
        {
            throw new WorkWorkflowException(exception.Message);
        }

        string update = command.Outcome == CompletionVerificationOutcome.Approved ? "was approved" : "was returned for further work";
        notifications.Add(issue.CurrentAssigneeId, "VerificationOutcome", "Verification outcome recorded", $"Your work on maintenance issue {issue.Reference} {update}.", issueId: issue.Id);
        await notifications.ReportOwnersForIssueAsync(issue.Id, "WorkStatus", "Maintenance work update", $"Work for maintenance issue {issue.Reference} {update}.", cancellationToken);

        await SaveAsync(cancellationToken);
    }

    private async Task MutateAssignedAsync(long issueId, string actorId, CancellationToken cancellationToken, Action<MaintenanceIssue> change)
    {
        var issue = await LoadAssignedForUpdateAsync(issueId, actorId, cancellationToken);
        try
        {
            change(issue);
        }
        catch (InvalidOperationException exception)
        {
            throw new WorkWorkflowException(exception.Message);
        }

        WorkActivity? latest = issue.WorkActivities.LastOrDefault();
        if (latest?.Type is WorkActivityType.WorkBlocked or WorkActivityType.WorkResumed)
        {
            string state = latest.Type == WorkActivityType.WorkBlocked ? "blocked" : "resumed";
            await notifications.ReportOwnersForIssueAsync(issue.Id, "WorkStatus", "Maintenance work update", $"Work for maintenance issue {issue.Reference} was {state}.", cancellationToken);
            await notifications.ReviewersAsync("WorkStatus", "Maintenance work update", $"Maintenance issue {issue.Reference} was {state}.", issue.Id, cancellationToken);
        }

        await SaveAsync(cancellationToken);
    }

    private async Task<MaintenanceIssue> LoadAssignedForUpdateAsync(long issueId, string actorId, CancellationToken cancellationToken)
    {
        await EnsureTechnicianAsync(actorId);
        var issue = await LoadForUpdateAsync(issueId, cancellationToken);
        if (issue.CurrentAssigneeId != actorId) throw new WorkWorkflowException("This maintenance issue is not assigned to your account.");
        return issue;
    }

    private async Task EnsureTechnicianAsync(string userId)
    {
        var technician = await users.FindByIdAsync(userId);
        if (technician is null || technician.LockoutEnd is { } until && until > clock.GetUtcNow()
            || !await users.IsInRoleAsync(technician, TriageRoles.Technician))
        {
            throw new WorkWorkflowException("An active Technician account is required.");
        }
    }

    private async Task EnsureVerifierAsync(string userId)
    {
        var verifier = await users.FindByIdAsync(userId);
        if (verifier is null
            || !await users.IsInRoleAsync(verifier, TriageRoles.Reviewer)
                && !await users.IsInRoleAsync(verifier, TriageRoles.Administrator))
        {
            throw new WorkWorkflowException("A triage reviewer or administrator account is required to verify work.");
        }
    }

    private async Task<MaintenanceIssue> LoadForUpdateAsync(long issueId, CancellationToken cancellationToken) =>
        await LoadIssue(db.MaintenanceIssues).SingleOrDefaultAsync(issue => issue.Id == issueId, cancellationToken)
        ?? throw new WorkWorkflowException("The maintenance issue was not found.");

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new WorkConflictException("Another user updated this work. Reload the issue and try again.", exception);
        }
    }

    private IQueryable<MaintenanceIssue> LoadIssues(IQueryable<MaintenanceIssue> query) => query
        .Include(issue => issue.Reports).ThenInclude(link => link.FaultReport).ThenInclude(report => report.Location)
        .Include(issue => issue.Reports).ThenInclude(link => link.FaultReport).ThenInclude(report => report.FaultCategory)
        .Include(issue => issue.WorkActivities);

    private IQueryable<MaintenanceIssue> LoadIssue(IQueryable<MaintenanceIssue> query) => LoadIssues(query)
        .Include(issue => issue.AssignmentHistory)
        .Include(issue => issue.CompletionSubmissions).ThenInclude(submission => submission.Verifications);

    private WorkQueueItem ToQueueItem(MaintenanceIssue issue, string currentAssignee)
    {
        MaintenanceIssueReportLink? link = issue.Reports.FirstOrDefault();
        var location = link?.FaultReport.Location.Name ?? "Location not recorded";
        var category = link?.FaultReport.FaultCategory.Name ?? "Category not recorded";
        var priority = triageOptions.Value.Priorities.FirstOrDefault(item =>
            string.Equals(item.Code, issue.PriorityCode, StringComparison.OrdinalIgnoreCase));
        string? blocker = issue.WorkStatus == MaintenanceWorkStatus.Blocked
            ? issue.WorkActivities.Where(item => item.Type == WorkActivityType.WorkBlocked)
                .OrderByDescending(item => item.OccurredAtUtc).ThenByDescending(item => item.Id)
                .Select(item => item.Details).FirstOrDefault()
            : null;
        return new WorkQueueItem(issue.Id, issue.Reference, issue.Title,
            link?.FaultReport.Description ?? "No linked report summary is available.", issue.WorkStatus.ToString(),
            issue.PriorityCode, priority?.Label ?? issue.PriorityCode, location, category,
            issue.AssignedAtUtc ?? issue.CreatedAtUtc, blocker, currentAssignee);
    }

    private async Task<WorkIssueDetails> ToDetailsAsync(MaintenanceIssue issue, CancellationToken cancellationToken)
    {
        var userIds = issue.WorkActivities.Select(activity => activity.ActorId)
            .Concat(issue.CompletionSubmissions.Select(submission => submission.SubmittedByUserId))
            .Concat(issue.CompletionSubmissions.SelectMany(submission => submission.Verifications.Select(item => item.VerifierId)))
            .Append(issue.CurrentAssigneeId ?? "")
            .Where(id => !string.IsNullOrWhiteSpace(id));
        var names = await ResolveNamesAsync(userIds, cancellationToken);
        var priority = triageOptions.Value.Priorities.FirstOrDefault(item =>
            string.Equals(item.Code, issue.PriorityCode, StringComparison.OrdinalIgnoreCase));
        var report = issue.Reports.FirstOrDefault()?.FaultReport;
        string? blocker = issue.WorkStatus == MaintenanceWorkStatus.Blocked
            ? issue.WorkActivities.Where(item => item.Type == WorkActivityType.WorkBlocked)
                .OrderByDescending(item => item.OccurredAtUtc).ThenByDescending(item => item.Id)
                .Select(item => item.Details).FirstOrDefault()
            : null;

        return new WorkIssueDetails(
            issue.Id,
            issue.Reference,
            issue.Title,
            report?.Description ?? "No linked report summary is available.",
            issue.WorkStatus.ToString(),
            priority?.Label ?? issue.PriorityCode,
            report?.Location.Name ?? "Location not recorded",
            report?.FaultCategory.Name ?? "Category not recorded",
            issue.CurrentAssigneeId is null ? "Unassigned" : names.GetValueOrDefault(issue.CurrentAssigneeId, "Former user"),
            blocker,
            issue.WorkActivities.OrderBy(item => item.OccurredAtUtc).ThenBy(item => item.Id)
                .Select(item => new WorkActivityItem(item.Type.ToString(), item.Details,
                    names.GetValueOrDefault(item.ActorId, "Former user"), item.OccurredAtUtc)).ToArray(),
            issue.CompletionSubmissions.OrderBy(item => item.SubmittedAtUtc).ThenBy(item => item.Id)
                .Select(item =>
                {
                    CompletionVerification? verification = item.Verifications.OrderByDescending(value => value.VerifiedAtUtc).ThenByDescending(value => value.Id).FirstOrDefault();
                    return new CompletionSubmissionItem(item.Id, item.WorkPerformed, item.Description, item.Notes,
                        names.GetValueOrDefault(item.SubmittedByUserId, "Former user"), item.SubmittedAtUtc,
                        verification?.Outcome.ToString(), verification?.Comments,
                        verification is null ? null : names.GetValueOrDefault(verification.VerifierId, "Former user"),
                        verification?.VerifiedAtUtc);
                }).ToArray());
    }

    private async Task<Dictionary<string, string>> ResolveNamesAsync(IEnumerable<string> userIds, CancellationToken cancellationToken)
    {
        string[] ids = userIds.Distinct().ToArray();
        return ids.Length == 0 ? new Dictionary<string, string>() : await db.Users.AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.UserName ?? user.Id, cancellationToken);
    }

    private async Task<string> GetUserNameAsync(string userId, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(user => user.Id == userId)
            .Select(user => user.UserName ?? user.Id).SingleOrDefaultAsync(cancellationToken) ?? "Former user";

    private static CompletionSubmission? LatestSubmission(MaintenanceIssue issue) => issue.CompletionSubmissions
        .OrderByDescending(item => item.SubmittedAtUtc).ThenByDescending(item => item.Id).FirstOrDefault();

    private static string ValidateText(string? value, string field, int min, int max)
    {
        string text = value?.Trim() ?? "";
        if (text.Length < min || text.Length > max) throw new WorkWorkflowException($"{field} must contain between {min} and {max} characters.");
        return text;
    }

    private static string ValidateOptionalText(string? value, string field, int max)
    {
        string text = value?.Trim() ?? "";
        if (text.Length > max) throw new WorkWorkflowException($"{field} must be {max} characters or fewer.");
        return text;
    }
}
