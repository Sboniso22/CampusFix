using System.Security.Claims;
using CampusFix.Application.Reporting;
using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using CampusFix.Infrastructure.Triage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusFix.Infrastructure.Reporting;

/// <summary>Explicitly invoked only by the Development-only demo seed command.</summary>
public static class DevelopmentDemoSeed
{
    private const string MarkerClaim = "campusfix:development-demo-account";
    private const string DemoPassword = "LocalCampusFixDemo!2026";

    public static async Task ApplyAsync(IServiceProvider root, CancellationToken cancellationToken = default)
    {
        await DevelopmentSeed.ApplyAsync(root, cancellationToken);
        using var scope = root.CreateScope();
        var services = scope.ServiceProvider;
        var users = services.GetRequiredService<UserManager<CampusFixUser>>();

        var reporter = await EnsureAccountAsync(users, "demo.reporter@campusfix.local", "Reporter", [], cancellationToken);
        var reviewer = await EnsureAccountAsync(users, "demo.verifier@campusfix.local", "Verifier", [TriageRoles.Reviewer], cancellationToken);
        var technician = await EnsureAccountAsync(users, "demo.technician@campusfix.local", "Technician", [TriageRoles.Technician], cancellationToken);
        var secondTechnician = await EnsureAccountAsync(users, "demo.technician2@campusfix.local", "Technician", [TriageRoles.Technician], cancellationToken);

        var db = services.GetRequiredService<CampusFixDbContext>();
        var campus = await db.Campuses.SingleOrDefaultAsync(item => item.Code == "DEV-CAMPUS" && item.IsActive, cancellationToken)
            ?? throw new InvalidOperationException("Run the Development seed before creating demo work.");
        var locationId = await db.Locations.Where(location => location.CampusId == campus.Id && location.IsActive)
            .OrderBy(location => location.Id).Select(location => location.Id).FirstOrDefaultAsync(cancellationToken);
        var categoryId = await db.FaultCategories.Where(category => category.IsActive)
            .OrderBy(category => category.Id).Select(category => category.Id).FirstOrDefaultAsync(cancellationToken);
        if (locationId == 0 || categoryId == 0) throw new InvalidOperationException("The synthetic development catalogue is incomplete.");

        string[] scenarios = ["active", "blocked", "verification", "completed"];
        foreach (string scenario in scenarios)
        {
            string description = $"M7 development demo record: {scenario} technician work on a synthetic hallway light fixture.";
            var report = await db.FaultReports.SingleOrDefaultAsync(item => item.ReporterId == reporter.Id
                && item.Description == description, cancellationToken);
            if (report is null)
            {
                string reference = await services.GetRequiredService<IReportService>().CreateAsync(
                    new CreateReportCommand(reporter.Id, campus.Id, locationId, categoryId, description), cancellationToken);
                report = await db.FaultReports.SingleAsync(item => item.Reference == reference, cancellationToken);
            }

            var link = await db.MaintenanceIssueReportLinks.SingleOrDefaultAsync(item => item.FaultReportId == report.Id, cancellationToken);
            long issueId;
            string assigneeId = scenario == "completed" ? secondTechnician.Id : technician.Id;
            if (link is null)
            {
                issueId = await services.GetRequiredService<ITriageService>().CreateIssueAsync(
                    new CreateMaintenanceIssueCommand(report.Id,
                        $"Synthetic {scenario} lighting work", scenario == "blocked" ? "elevated" : "routine",
                        "Development-only synthetic work created for local feature review.", reviewer.Id), cancellationToken);
                await services.GetRequiredService<ITriageService>().AssignAsync(
                    new AssignIssueCommand(issueId, assigneeId,
                        "Development demo assignment for local review.", reviewer.Id), cancellationToken);
            }
            else
            {
                issueId = link.MaintenanceIssueId;
            }

            await SeedScenarioAsync(services, issueId, scenario, assigneeId, reviewer.Id, cancellationToken);
        }
    }

    private static async Task<CampusFixUser> EnsureAccountAsync(
        UserManager<CampusFixUser> users,
        string email,
        string marker,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new CampusFixUser { UserName = email, Email = email, EmailConfirmed = true };
            IdentityResult created = await users.CreateAsync(user, DemoPassword);
            if (!created.Succeeded) throw new InvalidOperationException("A local demo account could not be created.");
            IdentityResult marked = await users.AddClaimAsync(user, new Claim(MarkerClaim, marker));
            if (!marked.Succeeded) throw new InvalidOperationException("A local demo account marker could not be saved.");
        }
        else
        {
            var existingClaims = await users.GetClaimsAsync(user);
            if (!existingClaims.Any(claim => claim.Type == MarkerClaim && claim.Value == marker))
            {
                throw new InvalidOperationException("A reserved development demo account already exists without its seed marker.");
            }
        }

        foreach (string role in roles)
        {
            if (!await users.IsInRoleAsync(user, role))
            {
                IdentityResult assigned = await users.AddToRoleAsync(user, role);
                if (!assigned.Succeeded) throw new InvalidOperationException("A local demo role could not be assigned.");
            }
        }

        if (marker == "Verifier" && await users.IsInRoleAsync(user, TriageRoles.Administrator))
        {
            IdentityResult removed = await users.RemoveFromRoleAsync(user, TriageRoles.Administrator);
            if (!removed.Succeeded) throw new InvalidOperationException("The local demo verifier could not be restricted to reviewer access.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        return user;
    }

    private static async Task SeedScenarioAsync(IServiceProvider services, long issueId, string scenario,
        string technicianId, string verifierId, CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<CampusFixDbContext>();
        var issue = await db.MaintenanceIssues.AsNoTracking().SingleAsync(item => item.Id == issueId, cancellationToken);
        var operations = services.GetRequiredService<ITechnicianOperationsService>();
        if (issue.WorkStatus == MaintenanceWorkStatus.Assigned)
        {
            await operations.StartAsync(new WorkActivityCommand(issueId, "Start the synthetic demo task.", technicianId), cancellationToken);
            issue = await db.MaintenanceIssues.AsNoTracking().SingleAsync(item => item.Id == issueId, cancellationToken);
        }

        if (scenario == "active")
        {
            if (!await db.WorkActivities.AnyAsync(item => item.MaintenanceIssueId == issueId && item.Type == WorkActivityType.ProgressUpdated, cancellationToken))
            {
                await operations.RecordProgressAsync(new WorkActivityCommand(issueId,
                    "Synthetic fixture inspected; replacement part is being prepared.", technicianId), cancellationToken);
            }
        }
        else if (scenario == "blocked" && issue.WorkStatus == MaintenanceWorkStatus.InProgress)
        {
            await operations.BlockAsync(new WorkActivityCommand(issueId,
                "Demo blocker: a synthetic replacement component is not yet available.", technicianId), cancellationToken);
        }
        else if ((scenario == "verification" || scenario == "completed") && issue.WorkStatus == MaintenanceWorkStatus.InProgress)
        {
            await operations.SubmitCompletionAsync(new CompleteWorkCommand(issueId,
                "Replaced a synthetic light fixture component.",
                "Synthetic completion record for the technician and reviewer preview.",
                "No evidence file is attached in this prototype.", technicianId), cancellationToken);
            issue = await db.MaintenanceIssues.AsNoTracking().SingleAsync(item => item.Id == issueId, cancellationToken);
        }

        if (scenario == "completed" && issue.WorkStatus == MaintenanceWorkStatus.PendingVerification)
        {
            var completionId = await db.CompletionSubmissions.Where(item => item.MaintenanceIssueId == issueId)
                .OrderByDescending(item => item.Id).Select(item => item.Id).FirstAsync(cancellationToken);
            await operations.VerifyAsync(new VerifyWorkCommand(issueId, completionId,
                CompletionVerificationOutcome.Approved, "Synthetic completion inspected and approved.", verifierId), cancellationToken);
        }
    }
}
