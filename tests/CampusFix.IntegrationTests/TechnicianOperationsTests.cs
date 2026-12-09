using System.Net;
using System.Text.RegularExpressions;
using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusFix.IntegrationTests;

public sealed class TechnicianOperationsTests(ReportingWebApplicationFactory factory) : IClassFixture<ReportingWebApplicationFactory>
{
    [Fact]
    public async Task AssignedTechnician_CanUpdateBlockSubmitAndRespondToVerification_ReturnAndApprovalAreAudited()
    {
        await factory.InitializeDatabaseAsync();
        using var reporter = NewClient();
        using var reviewer = NewClient();
        using var technician = NewClient();
        using var otherTechnician = NewClient();
        await ReportingWorkflowTests.SignInAsync(reporter, TestData.Reporter);
        await ReportingWorkflowTests.SignInAsync(reviewer, TestData.Reviewer);
        await ReportingWorkflowTests.SignInAsync(otherTechnician, TestData.SecondTechnician);

        long reportId = await CreateReportAsync(reporter);
        string reporterId;
        string reviewerId;
        string technicianId;
        long issueId;
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<CampusFixUser>>();
            reporterId = (await users.FindByEmailAsync(TestData.Reporter))!.Id;
            reviewerId = (await users.FindByEmailAsync(TestData.Reviewer))!.Id;
            var techUser = (await users.FindByEmailAsync(TestData.Technician))!;
            technicianId = techUser.Id;
            // Exercise the self-verification rule even for an account deliberately granted both test roles.
            await users.AddToRoleAsync(techUser, TriageRoles.Reviewer);
            var triage = scope.ServiceProvider.GetRequiredService<ITriageService>();
            issueId = await triage.CreateIssueAsync(new CreateMaintenanceIssueCommand(
                reportId, "Synthetic hallway lighting repair", "routine", "Verified synthetic issue for M7 workflow testing.", reviewerId), CancellationToken.None);
            await triage.AssignAsync(new AssignIssueCommand(issueId, technicianId,
                "Assign synthetic work to the test technician.", reviewerId), CancellationToken.None);
        }
        await ReportingWorkflowTests.SignInAsync(technician, TestData.Technician);

        using var queue = await technician.GetAsync("/TechnicianWork/Index");
        string queueHtml = await queue.Content.ReadAsStringAsync();
        Assert.True(queue.StatusCode == HttpStatusCode.OK, queueHtml);
        Assert.Contains("Synthetic hallway lighting repair", queueHtml);
        Assert.Contains("Synthetic test building", queueHtml);
        using var assignedDetails = await technician.GetAsync($"/TechnicianWork/Details/{issueId}");
        Assert.Equal(HttpStatusCode.OK, assignedDetails.StatusCode);
        Assert.Contains("Start work", await assignedDetails.Content.ReadAsStringAsync());
        using var crossAssignment = await otherTechnician.GetAsync($"/TechnicianWork/Details/{issueId}");
        Assert.Equal(HttpStatusCode.NotFound, crossAssignment.StatusCode);

        using (var invalidTransition = await PostFormAsync(technician, $"/TechnicianWork/Details/{issueId}", "/TechnicianWork/Block", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["Details"] = "Parts unavailable."
        }))
        {
            Assert.Equal(HttpStatusCode.OK, invalidTransition.StatusCode);
            Assert.Contains("Only active work can be blocked", await invalidTransition.Content.ReadAsStringAsync());
        }

        using (var start = await PostFormAsync(technician, $"/TechnicianWork/Details/{issueId}", "/TechnicianWork/Start", new()
        {
            ["issueId"] = issueId.ToString()
        })) Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);

        using (var progress = await PostFormAsync(technician, $"/TechnicianWork/Details/{issueId}", "/TechnicianWork/Progress", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["Details"] = "PRIVATE-OPS-Progress: inspected the fixture and isolated the fault."
        })) Assert.Equal(HttpStatusCode.Redirect, progress.StatusCode);

        using (var block = await PostFormAsync(technician, $"/TechnicianWork/Details/{issueId}", "/TechnicianWork/Block", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["Details"] = "Parts unavailable; replacement driver is required."
        })) Assert.Equal(HttpStatusCode.Redirect, block.StatusCode);

        using (var blockedQueue = await reviewer.GetAsync("/WorkVerification/Blocked"))
        {
            string html = await blockedQueue.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, blockedQueue.StatusCode);
            Assert.Contains("replacement driver is required", html);
        }

        using (var resume = await PostFormAsync(technician, $"/TechnicianWork/Details/{issueId}", "/TechnicianWork/Resume", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["Details"] = "Replacement driver received; access is now available."
        })) Assert.Equal(HttpStatusCode.Redirect, resume.StatusCode);

        using (var completion = await PostFormAsync(technician, $"/TechnicianWork/Details/{issueId}", "/TechnicianWork/SubmitCompletion", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["WorkPerformed"] = "Replaced the faulty light driver and secured the wiring.",
            ["Description"] = "Lighting was tested twice and is operating as expected.",
            ["Notes"] = "PRIVATE-OPS-Technician-only completion note."
        })) Assert.Equal(HttpStatusCode.Redirect, completion.StatusCode);

        using var verificationQueue = await reviewer.GetAsync("/WorkVerification/Index");
        Assert.Contains("Synthetic hallway lighting repair", await verificationQueue.Content.ReadAsStringAsync());
        using var verificationDetails = await reviewer.GetAsync($"/WorkVerification/Details/{issueId}");
        string verificationHtml = await verificationDetails.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, verificationDetails.StatusCode);
        Assert.Contains("Lighting was tested twice", verificationHtml);
        long completionId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
            completionId = await db.CompletionSubmissions.Where(item => item.MaintenanceIssueId == issueId)
                .Select(item => item.Id).SingleAsync();
            Assert.Equal(MaintenanceWorkStatus.PendingVerification,
                (await db.MaintenanceIssues.SingleAsync(issue => issue.Id == issueId)).WorkStatus);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var operations = scope.ServiceProvider.GetRequiredService<ITechnicianOperationsService>();
            await Assert.ThrowsAsync<WorkWorkflowException>(() => operations.VerifyAsync(new VerifyWorkCommand(
                issueId, completionId, CompletionVerificationOutcome.Approved,
                "Attempted self-verification.", technicianId), CancellationToken.None));
        }

        using (var missingReturnReason = await PostFormAsync(reviewer, $"/WorkVerification/Details/{issueId}", "/WorkVerification/Decide", new()
        {
            ["Decision.IssueId"] = issueId.ToString(),
            ["Decision.CompletionId"] = completionId.ToString(),
            ["Decision.Outcome"] = "ReturnedForWork",
            ["Decision.Comments"] = ""
        }))
        {
            string html = await missingReturnReason.Content.ReadAsStringAsync();
            Assert.True(missingReturnReason.StatusCode == HttpStatusCode.OK, $"{(int)missingReturnReason.StatusCode}: {html}");
            Assert.Contains("Return reason", html);
        }

        using (var returned = await PostFormAsync(reviewer, $"/WorkVerification/Details/{issueId}", "/WorkVerification/Decide", new()
        {
            ["Decision.IssueId"] = issueId.ToString(),
            ["Decision.CompletionId"] = completionId.ToString(),
            ["Decision.Outcome"] = "ReturnedForWork",
            ["Decision.Comments"] = "Please reseat and retest the light driver connection."
        })) Assert.Equal(HttpStatusCode.Redirect, returned.StatusCode);

        using (var techDetails = await technician.GetAsync($"/TechnicianWork/Details/{issueId}"))
        {
            string html = await techDetails.Content.ReadAsStringAsync();
            Assert.Contains("Further work requested", html);
            Assert.Contains("Please reseat and retest", html);
        }

        using (var resubmission = await PostFormAsync(technician, $"/TechnicianWork/Details/{issueId}", "/TechnicianWork/SubmitCompletion", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["WorkPerformed"] = "Reseated the connector and repeated the function test.",
            ["Description"] = "The fixture now passes the repeated operation check.",
            ["Notes"] = ""
        })) Assert.Equal(HttpStatusCode.Redirect, resubmission.StatusCode);

        using var latestReviewPage = await reviewer.GetAsync($"/WorkVerification/Details/{issueId}");
        long latestCompletionId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
            latestCompletionId = await db.CompletionSubmissions.Where(item => item.MaintenanceIssueId == issueId)
                .OrderByDescending(item => item.Id).Select(item => item.Id).FirstAsync();
        }

        using (var approved = await PostFormAsync(reviewer, $"/WorkVerification/Details/{issueId}", "/WorkVerification/Decide", new()
        {
            ["Decision.IssueId"] = issueId.ToString(),
            ["Decision.CompletionId"] = latestCompletionId.ToString(),
            ["Decision.Outcome"] = "Approved",
            ["Decision.Comments"] = "Completion checked and accepted."
        })) Assert.Equal(HttpStatusCode.Redirect, approved.StatusCode);

        using (var ownerReport = await reporter.GetAsync($"/Reports/Details/{reportId}"))
        {
            string html = await ownerReport.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, ownerReport.StatusCode);
            Assert.DoesNotContain("PRIVATE-OPS", html);
            Assert.DoesNotContain("Completion note", html);
        }

        using (var finalDetails = await technician.GetAsync($"/TechnicianWork/Details/{issueId}"))
        {
            string html = await finalDetails.Content.ReadAsStringAsync();
            Assert.Contains("Completed", html);
            Assert.Contains("VerificationApproved", html);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
            var issue = await db.MaintenanceIssues.Include(item => item.WorkActivities)
                .Include(item => item.CompletionSubmissions).ThenInclude(item => item.Verifications)
                .SingleAsync(item => item.Id == issueId);
            Assert.Equal(MaintenanceWorkStatus.Completed, issue.WorkStatus);
            Assert.Equal(8, issue.WorkActivities.Count);
            Assert.Equal(2, issue.CompletionSubmissions.Count);
            Assert.Equal(1, issue.CompletionSubmissions.SelectMany(item => item.Verifications).Count(item => item.Outcome == CompletionVerificationOutcome.ReturnedForWork));
            Assert.Equal(1, issue.CompletionSubmissions.SelectMany(item => item.Verifications).Count(item => item.Outcome == CompletionVerificationOutcome.Approved));
            Assert.All(issue.WorkActivities, activity => Assert.Equal(TimeSpan.Zero, activity.OccurredAtUtc.Offset));
            Assert.All(issue.CompletionSubmissions.SelectMany(item => item.Verifications), verification => Assert.Equal(reviewerId, verification.VerifierId));
            Assert.All(issue.WorkActivities.Where(activity => activity.Type != WorkActivityType.VerificationApproved
                && activity.Type != WorkActivityType.CompletionReturned), activity => Assert.Equal(technicianId, activity.ActorId));
            Assert.Equal(reporterId, (await db.FaultReports.SingleAsync(report => report.Id == reportId)).ReporterId);
        }
    }

    [Fact]
    public async Task AnonymousAndOrdinaryUsers_CannotOpenTechnicianOrVerificationQueues()
    {
        await factory.InitializeDatabaseAsync();
        using var anonymous = NewClient();
        using var ordinary = NewClient();
        await ReportingWorkflowTests.SignInAsync(ordinary, TestData.Other);
        using var anonymousQueue = await anonymous.GetAsync("/TechnicianWork/Index");
        using var ordinaryQueue = await ordinary.GetAsync("/TechnicianWork/Index");
        using var ordinaryVerifier = await ordinary.GetAsync("/WorkVerification/Index");
        Assert.Contains("Login", anonymousQueue.Headers.Location!.ToString());
        Assert.Contains("AccessDenied", ordinaryQueue.Headers.Location!.ToString());
        Assert.Contains("AccessDenied", ordinaryVerifier.Headers.Location!.ToString());
    }

    private HttpClient NewClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    private async Task<long> CreateReportAsync(HttpClient reporter)
    {
        using var page = await reporter.GetAsync("/Reports/Create");
        var fields = await ReportingWorkflowTests.ReadFormAsync(page);
        fields["CampusId"] = factory.CampusId;
        fields["LocationId"] = factory.LocationId;
        fields["FaultCategoryId"] = factory.CategoryId;
        fields["Description"] = "Synthetic light fixture needs a maintenance inspection.";
        using var response = await reporter.PostAsync("/Reports/Create", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        string reference = Regex.Match(response.Headers.Location!.ToString(), "CF-2026-[A-Z2-9]+").Value;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        return await db.FaultReports.Where(report => report.Reference == reference).Select(report => report.Id).SingleAsync();
    }

    private static async Task<HttpResponseMessage> PostFormAsync(HttpClient client, string pageUrl, string postUrl, Dictionary<string, string> fields)
    {
        using var page = await client.GetAsync(pageUrl);
        var values = await ReportingWorkflowTests.ReadFormAsync(page);
        foreach (var field in fields) values[field.Key] = field.Value;
        return await client.PostAsync(postUrl, new FormUrlEncodedContent(values));
    }
}
