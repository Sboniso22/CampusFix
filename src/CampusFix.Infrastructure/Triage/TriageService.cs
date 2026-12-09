using System.Security.Cryptography;
using System.Text;
using CampusFix.Application.Reporting;
using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using CampusFix.Infrastructure.Reporting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CampusFix.Infrastructure.Triage;

public sealed class TriageService(
    CampusFixDbContext db,
    UserManager<CampusFixUser> users,
    TimeProvider clock,
    IOptions<TriageOptions> options,
    NotificationWriter notifications) : ITriageService
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "about", "after", "again", "also", "been", "before", "being", "could", "from", "have", "into",
        "issue", "near", "over", "that", "their", "there", "these", "they", "this", "through", "under",
        "very", "were", "when", "where", "which", "with", "would"
    };

    public IReadOnlyList<TriagePriorityOption> GetPriorities()
    {
        var configured = options.Value.Priorities;
        if (configured.Count is < 2 or > 10
            || configured.Any(item => string.IsNullOrWhiteSpace(item.Code)
                || string.IsNullOrWhiteSpace(item.Label)
                || string.IsNullOrWhiteSpace(item.Guidance))
            || configured.Select(item => item.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count() != configured.Count)
        {
            throw new InvalidOperationException("Triage priority configuration must contain 2 to 10 unique, complete options.");
        }

        return configured.Select(item => new TriagePriorityOption
        {
            Code = item.Code.Trim(),
            Label = item.Label.Trim(),
            Guidance = item.Guidance.Trim()
        }).ToArray();
    }

    public async Task<IReadOnlyList<TriageQueueItem>> GetQueueAsync(
        TriageQueueFilter filter,
        CancellationToken cancellationToken)
    {
        if (filter.CampusId is < 1 || filter.CategoryId is < 1)
        {
            throw new TriageValidationException("Choose a valid campus or fault category filter.");
        }

        IQueryable<FaultReport> query = db.FaultReports.AsNoTracking()
            .Include(report => report.Campus)
            .Include(report => report.Location)
            .Include(report => report.FaultCategory)
            .Include(report => report.StatusHistory)
            .Include(report => report.IssueLinks).ThenInclude(link => link.MaintenanceIssue);

        if (filter.CampusId.HasValue)
        {
            query = query.Where(report => report.CampusId == filter.CampusId.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(report => report.FaultCategoryId == filter.CategoryId.Value);
        }

        ReportStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            if (!Enum.TryParse(filter.Status, true, out ReportStatus requestedStatus)
                || !Enum.IsDefined(requestedStatus))
            {
                throw new TriageValidationException("Choose a valid report status filter.");
            }

            statusFilter = requestedStatus;
        }

        string? priorityFilter = null;
        if (!string.IsNullOrWhiteSpace(filter.PriorityCode))
        {
            priorityFilter = GetPriority(filter.PriorityCode).Code;
        }

        var reports = await query.OrderByDescending(report => report.Id)
            .Take(250)
            .ToListAsync(cancellationToken);

        var assigneeIds = reports.SelectMany(report => report.IssueLinks)
            .Select(link => link.MaintenanceIssue.CurrentAssigneeId)
            .Where(id => id is not null)
            .Distinct()
            .ToArray();
        var assignees = assigneeIds.Length == 0
            ? new Dictionary<string, string>()
            : await db.Users.AsNoTracking()
                .Where(user => assigneeIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.UserName ?? user.Id, cancellationToken);
        var priorityOptions = GetPriorities().ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);

        return reports.Select(report =>
        {
            var link = report.IssueLinks.SingleOrDefault();
            string? priorityCode = link?.MaintenanceIssue.PriorityCode;
            string? assignee = link?.MaintenanceIssue.CurrentAssigneeId is { } assigneeId
                && assignees.TryGetValue(assigneeId, out var name) ? name : null;
            return new TriageQueueItem(
                report.Id,
                report.Reference,
                report.Campus.Name,
                report.Location.Name,
                report.FaultCategory.Name,
                report.SubmittedAtUtc,
                CurrentStatus(report).ToString(),
                priorityCode,
                priorityCode is not null && priorityOptions.TryGetValue(priorityCode, out var priority) ? priority.Label : null,
                link?.MaintenanceIssue.Reference,
                assignee);
        })
            .Where(item => statusFilter is null || item.Status == statusFilter.Value.ToString())
            .Where(item => priorityFilter is null || string.Equals(item.PriorityCode, priorityFilter, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.SubmittedAtUtc)
            .ThenByDescending(item => item.ReportId)
            .ToArray();
    }

    public async Task<TriageReportDetails?> GetReportAsync(long reportId, CancellationToken cancellationToken)
    {
        var report = await LoadReportDetails(db.FaultReports.AsNoTracking())
            .SingleOrDefaultAsync(item => item.Id == reportId, cancellationToken);
        if (report is null)
        {
            return null;
        }

        var reviews = report.TriageReviews.OrderBy(review => review.ReviewedAtUtc).ThenBy(review => review.Id).ToArray();
        var reviewerIds = reviews.Select(review => review.ReviewerId).Distinct().ToArray();
        var reviewerNames = reviewerIds.Length == 0
            ? new Dictionary<string, string>()
            : await db.Users.AsNoTracking().Where(user => reviewerIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.UserName ?? user.Id, cancellationToken);
        var candidates = await GetCandidatesAsync(report, cancellationToken);
        var link = report.IssueLinks.SingleOrDefault();
        string? assignee = link?.MaintenanceIssue.CurrentAssigneeId is { } assigneeId
            ? await GetUserNameAsync(assigneeId, cancellationToken)
            : null;
        string? priorityCode = link?.MaintenanceIssue.PriorityCode;
        var priority = priorityCode is null ? null : FindPriority(priorityCode);

        var details = new ReportDetails(
            report.Id,
            report.Reference,
            report.Description,
            report.CampusId,
            report.Campus.Name,
            report.LocationId,
            report.Location.Name,
            report.FaultCategoryId,
            report.FaultCategory.Name,
            report.SubmittedAtUtc,
            CurrentStatus(report).ToString(),
            report.StatusHistory.OrderBy(item => item.ChangedAtUtc).ThenBy(item => item.Id)
                .Select(item => new ReportStatusItem(item.Status.ToString(), item.ChangedAtUtc, item.ChangedByUserId, item.Note))
                .ToArray());

        return new TriageReportDetails(
            details,
            link?.MaintenanceIssueId,
            link?.MaintenanceIssue.Reference,
            priorityCode,
            priority?.Label,
            assignee,
            reviews.Select(review => new TriageReviewItem(
                review.Outcome.ToString(),
                review.Reason,
                reviewerNames.GetValueOrDefault(review.ReviewerId, "Former user"),
                review.ReviewedAtUtc)).ToArray(),
            candidates);
    }

    public async Task<IReadOnlyList<TriageIssueOption>> GetIssuesAsync(CancellationToken cancellationToken)
    {
        var issueRows = await db.MaintenanceIssues.AsNoTracking()
            .OrderByDescending(issue => issue.Id)
            .Select(issue => new { issue.Id, issue.Reference, issue.Title, issue.PriorityCode })
            .Take(200)
            .ToListAsync(cancellationToken);
        return issueRows.Select(issue => new TriageIssueOption(
            issue.Id,
            issue.Reference,
            issue.Title,
            FindPriority(issue.PriorityCode)?.Label ?? "Unconfigured priority")).ToArray();
    }

    public async Task<IReadOnlyList<TechnicianOption>> GetTechniciansAsync(CancellationToken cancellationToken)
    {
        var technicians = await users.GetUsersInRoleAsync(TriageRoles.Technician);
        DateTimeOffset now = clock.GetUtcNow();
        return technicians.Where(user => user.LockoutEnd is null || user.LockoutEnd <= now)
            .OrderBy(user => user.UserName)
            .Select(user => new TechnicianOption(user.Id, user.UserName ?? user.Id))
            .ToArray();
    }

    public async Task<long> CreateIssueAsync(CreateMaintenanceIssueCommand command, CancellationToken cancellationToken)
    {
        ValidateActor(command.ActorId);
        string title = ValidateText(command.Title, "Issue title", 5, 180);
        string reason = ValidateText(command.Reason, "Reason", 5, 1000);
        TriagePriorityOption priority = GetPriority(command.PriorityCode);
        var report = await LoadReportForUpdate(command.ReportId, cancellationToken)
            ?? throw new TriageValidationException("The report no longer exists.");
        EnsureCanLink(report);

        var issue = new MaintenanceIssue(
            GenerateIssueReference(clock.GetUtcNow()),
            title,
            priority.Code,
            reason,
            command.ActorId,
            clock.GetUtcNow());
        report.LinkToMaintenanceIssue(issue, reason, command.ActorId, clock.GetUtcNow());
        db.MaintenanceIssues.Add(issue);
        notifications.Add(report.ReporterId, "ReportLinked", "Report linked to maintenance work", $"Report {report.Reference} has been linked to maintenance issue {issue.Reference}.", report.Id);
        await SaveWorkflowAsync(cancellationToken);
        return issue.Id;
    }

    public async Task LinkReportAsync(LinkReportCommand command, CancellationToken cancellationToken)
    {
        ValidateActor(command.ActorId);
        string reason = ValidateText(command.Reason, "Link reason", 5, 1000);
        var report = await LoadReportForUpdate(command.ReportId, cancellationToken)
            ?? throw new TriageValidationException("The report no longer exists.");
        var issue = await db.MaintenanceIssues.Include(item => item.Reports)
            .SingleOrDefaultAsync(item => item.Id == command.IssueId, cancellationToken)
            ?? throw new TriageValidationException("Choose an existing maintenance issue.");
        EnsureCanLink(report);

        long[] linkedReportIds = issue.Reports.Select(link => link.FaultReportId).ToArray();
        if (linkedReportIds.Length != 0 && await db.UnrelatedReportDecisions.AnyAsync(decision =>
                (decision.ReportIdLow == report.Id && linkedReportIds.Contains(decision.ReportIdHigh))
                || (decision.ReportIdHigh == report.Id && linkedReportIds.Contains(decision.ReportIdLow)), cancellationToken))
        {
            throw new TriageValidationException("A report marked unrelated to this issue cannot be linked to it.");
        }

        report.LinkToMaintenanceIssue(issue, reason, command.ActorId, clock.GetUtcNow());
        notifications.Add(report.ReporterId, "ReportLinked", "Report linked to maintenance work", $"Report {report.Reference} has been linked to maintenance issue {issue.Reference}.", report.Id);
        await SaveWorkflowAsync(cancellationToken);
    }

    public async Task RecordReviewAsync(RecordReviewCommand command, CancellationToken cancellationToken)
    {
        ValidateActor(command.ReviewerId);
        string reason = ValidateText(command.Reason, "Review reason", 5, 1000);
        if (command.Outcome is < TriageReviewOutcome.AcceptedForMaintenance or > TriageReviewOutcome.NoMaintenanceAction)
        {
            throw new TriageValidationException("Choose a valid review outcome.");
        }

        var report = await LoadReportForUpdate(command.ReportId, cancellationToken)
            ?? throw new TriageValidationException("The report no longer exists.");
        try
        {
            report.RecordTriageReview(command.Outcome, reason, command.ReviewerId, clock.GetUtcNow());
        }
        catch (InvalidOperationException exception)
        {
            throw new TriageValidationException(exception.Message);
        }

        notifications.Add(report.ReporterId, "ReportReviewed", "Your report was reviewed", $"Report {report.Reference} was reviewed. Its status is now Triaged.", report.Id);

        await SaveWorkflowAsync(cancellationToken);
    }

    public async Task MarkUnrelatedAsync(MarkUnrelatedCommand command, CancellationToken cancellationToken)
    {
        ValidateActor(command.ActorId);
        string reason = ValidateText(command.Reason, "Unrelated decision reason", 5, 1000);
        if (command.ReportId == command.CandidateReportId)
        {
            throw new TriageValidationException("A report cannot be marked unrelated to itself.");
        }

        var report = await LoadReportForUpdate(command.ReportId, cancellationToken)
            ?? throw new TriageValidationException("The report no longer exists.");
        var candidate = await LoadReportForUpdate(command.CandidateReportId, cancellationToken)
            ?? throw new TriageValidationException("The candidate report no longer exists.");
        if (report.IssueLinks.Any(source => candidate.IssueLinks.Any(target =>
                target.MaintenanceIssueId == source.MaintenanceIssueId)))
        {
            throw new TriageValidationException("Reports already linked to the same issue cannot be marked unrelated.");
        }

        if (report.CampusId != candidate.CampusId || GetMatchingSignals(report, candidate).Count == 0)
        {
            throw new TriageValidationException("Choose a currently suggested related-report candidate.");
        }

        var decision = new UnrelatedReportDecision(report.Id, candidate.Id, command.ActorId, reason, clock.GetUtcNow());
        if (await db.UnrelatedReportDecisions.AnyAsync(item =>
                item.ReportIdLow == decision.ReportIdLow && item.ReportIdHigh == decision.ReportIdHigh, cancellationToken))
        {
            throw new TriageValidationException("These reports have already been marked unrelated.");
        }

        report.RecordUnrelatedCandidate(reason, command.ActorId, clock.GetUtcNow());
        db.UnrelatedReportDecisions.Add(decision);
        await SaveWorkflowAsync(cancellationToken);
    }

    public async Task<TriageIssueDetails?> GetIssueAsync(long issueId, CancellationToken cancellationToken)
    {
        var issue = await db.MaintenanceIssues.AsNoTracking()
            .Include(item => item.Reports).ThenInclude(link => link.FaultReport).ThenInclude(report => report.Location)
            .Include(item => item.Reports).ThenInclude(link => link.FaultReport).ThenInclude(report => report.FaultCategory)
            .Include(item => item.AssignmentHistory)
            .Include(item => item.PriorityHistory)
            .SingleOrDefaultAsync(item => item.Id == issueId, cancellationToken);
        if (issue is null)
        {
            return null;
        }

        var userIds = issue.AssignmentHistory.SelectMany(history => new[]
            {
                history.PreviousTechnicianId, history.NewTechnicianId, history.AssignedByUserId
            })
            .Append(issue.CreatedByUserId)
            .Append(issue.CurrentAssigneeId)
            .Concat(issue.PriorityHistory.Select(history => history.ChangedByUserId))
            .Where(id => id is not null)
            .Distinct()
            .Cast<string>()
            .ToArray();
        var names = userIds.Length == 0
            ? new Dictionary<string, string>()
            : await db.Users.AsNoTracking().Where(user => userIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.UserName ?? user.Id, cancellationToken);
        var priority = FindPriority(issue.PriorityCode);

        return new TriageIssueDetails(
            issue.Id,
            issue.Reference,
            issue.Title,
            issue.PriorityCode,
            priority?.Label ?? "Unconfigured priority",
            priority?.Guidance ?? "Priority guidance is not configured.",
            names.GetValueOrDefault(issue.CreatedByUserId, "Former user"),
            issue.CreatedAtUtc,
            issue.CurrentAssigneeId is null ? null : names.GetValueOrDefault(issue.CurrentAssigneeId, "Former user"),
            issue.Reports.OrderBy(link => link.LinkedAtUtc).Select(link => new TriageIssueReportItem(
                link.FaultReportId,
                link.FaultReport.Reference,
                link.FaultReport.Location.Name,
                link.FaultReport.FaultCategory.Name,
                link.FaultReport.SubmittedAtUtc)).ToArray(),
            issue.AssignmentHistory.OrderBy(item => item.AssignedAtUtc).ThenBy(item => item.Id)
                .Select(item => new TriageAssignmentHistoryItem(
                    item.PreviousTechnicianId is null ? null : names.GetValueOrDefault(item.PreviousTechnicianId, "Former user"),
                    names.GetValueOrDefault(item.NewTechnicianId, "Former user"),
                    names.GetValueOrDefault(item.AssignedByUserId, "Former user"),
                    item.Reason,
                    item.AssignedAtUtc)).ToArray(),
            issue.PriorityHistory.OrderBy(item => item.ChangedAtUtc).ThenBy(item => item.Id)
                .Select(item => new TriagePriorityHistoryItem(
                    item.PreviousPriorityCode is null ? null : FindPriority(item.PreviousPriorityCode)?.Label ?? item.PreviousPriorityCode,
                    FindPriority(item.NewPriorityCode)?.Label ?? item.NewPriorityCode,
                    names.GetValueOrDefault(item.ChangedByUserId, "Former user"),
                    item.Reason,
                    item.ChangedAtUtc)).ToArray());
    }

    public async Task SetPriorityAsync(SetIssuePriorityCommand command, CancellationToken cancellationToken)
    {
        ValidateActor(command.ActorId);
        string reason = ValidateText(command.Reason, "Priority change reason", 5, 1000);
        var priority = GetPriority(command.PriorityCode);
        var issue = await db.MaintenanceIssues.SingleOrDefaultAsync(item => item.Id == command.IssueId, cancellationToken)
            ?? throw new TriageValidationException("The maintenance issue no longer exists.");
        try
        {
            issue.ChangePriority(priority.Code, command.ActorId, reason, clock.GetUtcNow());
        }
        catch (InvalidOperationException exception)
        {
            throw new TriageValidationException(exception.Message);
        }

        await SaveWorkflowAsync(cancellationToken);
    }

    public async Task AssignAsync(AssignIssueCommand command, CancellationToken cancellationToken)
    {
        ValidateActor(command.ActorId);
        string reason = ValidateText(command.Reason, "Assignment reason", 5, 1000);
        var issue = await db.MaintenanceIssues.SingleOrDefaultAsync(item => item.Id == command.IssueId, cancellationToken)
            ?? throw new TriageValidationException("The maintenance issue no longer exists.");
        var technician = await users.FindByIdAsync(command.TechnicianId);
        if (technician is null
            || technician.LockoutEnd is { } lockoutEnd && lockoutEnd > clock.GetUtcNow()
            || !await users.IsInRoleAsync(technician, TriageRoles.Technician))
        {
            throw new TriageValidationException("Choose an active account with the Technician role.");
        }

        try
        {
            issue.Assign(technician.Id, command.ActorId, reason, clock.GetUtcNow());
        }
        catch (InvalidOperationException exception)
        {
            throw new TriageValidationException(exception.Message);
        }

        notifications.Add(technician.Id, "IssueAssigned", "Maintenance work assigned", $"Maintenance issue {issue.Reference} has been assigned to you.", issueId: issue.Id);
        await notifications.ReportOwnersForIssueAsync(issue.Id, "IssueAssigned", "Maintenance work assigned", $"Maintenance issue {issue.Reference} has been assigned.", cancellationToken);
        await SaveWorkflowAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<RelatedReportCandidate>> GetCandidatesAsync(FaultReport source, CancellationToken cancellationToken)
    {
        var excludedPairs = await db.UnrelatedReportDecisions.AsNoTracking()
            .Where(decision => decision.ReportIdLow == source.Id || decision.ReportIdHigh == source.Id)
            .Select(decision => decision.ReportIdLow == source.Id ? decision.ReportIdHigh : decision.ReportIdLow)
            .ToListAsync(cancellationToken);
        var excluded = excludedPairs.ToHashSet();
        var sourceIssueIds = source.IssueLinks.Select(link => link.MaintenanceIssueId).ToHashSet();
        var candidates = await db.FaultReports.AsNoTracking()
            .Where(report => report.Id != source.Id && report.CampusId == source.CampusId
                )
            .Include(report => report.Campus)
            .Include(report => report.Location)
            .Include(report => report.FaultCategory)
            .Include(report => report.StatusHistory)
            .Include(report => report.IssueLinks).ThenInclude(link => link.MaintenanceIssue)
            .OrderByDescending(report => report.Id)
            .Take(250)
            .ToListAsync(cancellationToken);

        return candidates.Where(candidate => !excluded.Contains(candidate.Id))
            .Select(candidate => new
            {
                Report = candidate,
                Link = candidate.IssueLinks.SingleOrDefault(),
                Signals = GetMatchingSignals(source, candidate)
            })
            .Where(item => item.Signals.Count != 0
                && (item.Link is null || !sourceIssueIds.Contains(item.Link.MaintenanceIssueId)))
            .OrderByDescending(item => item.Signals.Count)
            .ThenByDescending(item => item.Report.SubmittedAtUtc)
            .ThenByDescending(item => item.Report.Id)
            .Take(12)
            .Select(item => new RelatedReportCandidate(
                item.Report.Id,
                item.Report.Reference,
                item.Report.Campus.Name,
                item.Report.Location.Name,
                item.Report.FaultCategory.Name,
                item.Report.SubmittedAtUtc,
                CurrentStatus(item.Report).ToString(),
                item.Link?.MaintenanceIssue.Reference,
                item.Link?.MaintenanceIssueId,
                item.Signals))
            .ToArray();
    }

    private static IReadOnlyList<string> GetMatchingSignals(FaultReport source, FaultReport candidate)
    {
        var signals = new List<string>();
        if (source.LocationId == candidate.LocationId)
        {
            signals.Add("Same campus and location");
        }

        if (source.FaultCategoryId == candidate.FaultCategoryId)
        {
            signals.Add("Same fault category");
        }

        string[] sharedTerms = GetDescriptionTerms(source.Description)
            .Intersect(GetDescriptionTerms(candidate.Description), StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Take(4)
            .ToArray();
        if (sharedTerms.Length != 0)
        {
            signals.Add($"Shared description terms: {string.Join(", ", sharedTerms)}");
        }

        return signals;
    }

    private static HashSet<string> GetDescriptionTerms(string description)
    {
        string normalized = new(description.Select(character => char.IsLetterOrDigit(character)
            ? char.ToLowerInvariant(character)
            : ' ').ToArray());
        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(term => term.Length >= 4 && !StopWords.Contains(term))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private IQueryable<FaultReport> LoadReportDetails(IQueryable<FaultReport> query) => query
        .Include(report => report.Campus)
        .Include(report => report.Location)
        .Include(report => report.FaultCategory)
        .Include(report => report.StatusHistory)
        .Include(report => report.TriageReviews)
        .Include(report => report.IssueLinks).ThenInclude(link => link.MaintenanceIssue);

    private Task<FaultReport?> LoadReportForUpdate(long reportId, CancellationToken cancellationToken) =>
        LoadReportDetails(db.FaultReports).SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    private static void EnsureCanLink(FaultReport report)
    {
        if (report.IssueLinks.Count != 0)
        {
            throw new TriageValidationException("This report is already linked to a maintenance issue.");
        }

        if (report.TriageReviews.OrderByDescending(review => review.ReviewedAtUtc).ThenByDescending(review => review.Id)
            .FirstOrDefault()?.Outcome == TriageReviewOutcome.NoMaintenanceAction)
        {
            throw new TriageValidationException("Record a new accepted review before linking a report previously marked as requiring no maintenance action.");
        }
    }

    private TriagePriorityOption GetPriority(string code)
    {
        TriagePriorityOption? priority = FindPriority(code);
        return priority ?? throw new TriageValidationException("Choose one of the configured priority values.");
    }

    private TriagePriorityOption? FindPriority(string code) => GetPriorities()
        .FirstOrDefault(option => string.Equals(option.Code, code, StringComparison.OrdinalIgnoreCase));

    private async Task<string> GetUserNameAsync(string userId, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(user => user.Id == userId)
            .Select(user => user.UserName ?? user.Id).SingleOrDefaultAsync(cancellationToken) ?? "Former user";

    private async Task SaveWorkflowAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new TriageConflictException("Another reviewer changed this item. Reload it and try again.", exception);
        }
    }

    private static ReportStatus CurrentStatus(FaultReport report) => report.StatusHistory
        .OrderByDescending(item => item.ChangedAtUtc)
        .ThenByDescending(item => item.Id)
        .Select(item => item.Status)
        .FirstOrDefault();

    private static void ValidateActor(string actorId)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            throw new TriageValidationException("The authenticated actor could not be identified.");
        }
    }

    private static string ValidateText(string? value, string field, int minimumLength, int maximumLength)
    {
        string normalized = value?.Trim() ?? "";
        if (normalized.Length < minimumLength || normalized.Length > maximumLength)
        {
            throw new TriageValidationException($"{field} must contain between {minimumLength} and {maximumLength} characters.");
        }

        return normalized;
    }

    private static string GenerateIssueReference(DateTimeOffset instantUtc)
    {
        const string alphabet = "23456789ABCDEFGHJKMNPQRSTVWXYZ";
        var suffix = new StringBuilder(10);
        for (var index = 0; index < 10; index++)
        {
            suffix.Append(alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)]);
        }

        return $"CFI-{instantUtc.UtcDateTime:yyyy}-{suffix}";
    }
}
