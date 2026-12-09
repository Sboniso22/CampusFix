using System.Net;
using System.Text.RegularExpressions;
using CampusFix.Application.Reporting;
using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusFix.IntegrationTests;

public sealed class TriageWorkflowTests(ReportingWebApplicationFactory factory) : IClassFixture<ReportingWebApplicationFactory>
{
    [Fact]
    public async Task ConcurrentReview_RejectsAStaleWriteAndKeepsOneAuditEvent()
    {
        await factory.InitializeDatabaseAsync();
        using var reporter = NewClient();
        await ReportingWorkflowTests.SignInAsync(reporter, TestData.Reporter);
        long reportId = await CreateReportAsync(reporter, "A ventilation fan vibrates in the synthetic hallway.");
        string reviewerId;
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<CampusFixUser>>();
            reviewerId = (await userManager.FindByEmailAsync(TestData.Reviewer))!.Id;
        }

        using var firstScope = factory.Services.CreateScope();
        using var secondScope = factory.Services.CreateScope();
        var firstContext = firstScope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        var secondContext = secondScope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        var firstCopy = await firstContext.FaultReports.Include(report => report.StatusHistory).Include(report => report.TriageReviews)
            .SingleAsync(report => report.Id == reportId);
        var staleCopy = await secondContext.FaultReports.Include(report => report.StatusHistory).Include(report => report.TriageReviews)
            .SingleAsync(report => report.Id == reportId);
        firstCopy.RecordTriageReview(TriageReviewOutcome.AcceptedForMaintenance, "First reviewer decision.", reviewerId, DateTimeOffset.UtcNow);
        staleCopy.RecordTriageReview(TriageReviewOutcome.NeedsFollowUp, "Stale concurrent decision.", reviewerId, DateTimeOffset.UtcNow);
        await firstContext.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondContext.SaveChangesAsync());

        using var verificationScope = factory.Services.CreateScope();
        var verificationContext = verificationScope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        Assert.Equal(1, await verificationContext.TriageReviews.CountAsync(review => review.FaultReportId == reportId));
    }

    [Fact]
    public async Task Reviewer_TriagesLinksAndAssignsWhilePreservingReporterVisibility()
    {
        await factory.InitializeDatabaseAsync();
        using var reporter = NewClient();
        using var reviewer = NewClient();
        using var ordinary = NewClient();
        await ReportingWorkflowTests.SignInAsync(reporter, TestData.Reporter);
        await ReportingWorkflowTests.SignInAsync(reviewer, TestData.Reviewer);
        await ReportingWorkflowTests.SignInAsync(ordinary, TestData.Other);

        using var reporterQueue = await ordinary.GetAsync("/Triage/Index");
        Assert.Equal(HttpStatusCode.Redirect, reporterQueue.StatusCode);
        Assert.Contains("AccessDenied", reporterQueue.Headers.Location!.ToString());
        using var anonymous = NewClient();
        using var anonymousQueue = await anonymous.GetAsync("/Triage/Index");
        Assert.Equal(HttpStatusCode.Redirect, anonymousQueue.StatusCode);
        Assert.Contains("Login", anonymousQueue.Headers.Location!.ToString());

        long firstReportId = await CreateReportAsync(reporter, "First lamp flickers beside the north hallway door.");
        long secondReportId = await CreateReportAsync(reporter, "Another lamp flickers near the north hallway entrance.");
        long thirdReportId = await CreateReportAsync(reporter, "The lamp flickers beside the north hallway stairs.");

        using var queue = await reviewer.GetAsync("/Triage/Index");
        string queueHtml = await queue.Content.ReadAsStringAsync();
        Assert.True(queue.StatusCode == HttpStatusCode.OK, await queue.Content.ReadAsStringAsync());
        Assert.Contains(await GetReferenceAsync(firstReportId), queueHtml);

        using var reportDetails = await reviewer.GetAsync($"/Triage/Details/{firstReportId}");
        string detailsHtml = await reportDetails.Content.ReadAsStringAsync();
        string secondReference = await GetReferenceAsync(secondReportId);
        string thirdReference = await GetReferenceAsync(thirdReportId);
        Assert.Equal(HttpStatusCode.OK, reportDetails.StatusCode);
        Assert.Contains(secondReference, detailsHtml);
        Assert.Contains(thirdReference, detailsHtml);
        Assert.Contains("Same campus and location", detailsHtml);
        Assert.DoesNotContain($"/Triage/Details/{firstReportId}", detailsHtml);

        using (var review = await PostFormAsync(reviewer, $"/Triage/Details/{firstReportId}", "/Triage/Review", new()
        {
            ["ReportId"] = firstReportId.ToString(),
            ["Outcome"] = "AcceptedForMaintenance",
            ["Reason"] = "The reported fault is valid and needs maintenance work."
        }))
        {
            Assert.Equal(HttpStatusCode.Redirect, review.StatusCode);
        }

        string unknownPriorityHtml;
        using (var invalidPriority = await PostFormAsync(reviewer, $"/Triage/Details/{firstReportId}", "/Triage/CreateIssue", new()
        {
            ["ReportId"] = firstReportId.ToString(),
            ["Title"] = "North hallway lamp fault",
            ["PriorityCode"] = "unconfigured",
            ["Reason"] = "The reviewer selected a test value not in configuration."
        }))
        {
            Assert.Equal(HttpStatusCode.OK, invalidPriority.StatusCode);
            unknownPriorityHtml = await invalidPriority.Content.ReadAsStringAsync();
        }
        Assert.Contains("configured priority", unknownPriorityHtml, StringComparison.OrdinalIgnoreCase);

        long issueId;
        using (var createIssue = await PostFormAsync(reviewer, $"/Triage/Details/{firstReportId}", "/Triage/CreateIssue", new()
        {
            ["ReportId"] = firstReportId.ToString(),
            ["Title"] = "North hallway lamp fault",
            ["PriorityCode"] = "routine",
            ["Reason"] = "These reports describe a single recurring lamp fault."
        }))
        {
            Assert.Equal(HttpStatusCode.Redirect, createIssue.StatusCode);
            Assert.Contains("/Triage/Issue/", createIssue.Headers.Location!.ToString());
            issueId = long.Parse(Regex.Match(createIssue.Headers.Location!.ToString(), @"/Triage/Issue/(\d+)").Groups[1].Value);
        }

        using (var link = await PostFormAsync(reviewer, $"/Triage/Details/{secondReportId}", "/Triage/LinkReport", new()
        {
            ["ReportId"] = secondReportId.ToString(),
            ["IssueId"] = issueId.ToString(),
            ["Reason"] = "Same location and fault description match the linked work item."
        }))
        {
            Assert.Equal(HttpStatusCode.Redirect, link.StatusCode);
        }

        string reviewerId;
        string technicianId;
        string secondTechnicianId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<CampusFixUser>>();
            var reviewerUser = await userManager.FindByEmailAsync(TestData.Reviewer);
            var technician = await userManager.FindByEmailAsync(TestData.Technician);
            var secondTechnician = await userManager.FindByEmailAsync(TestData.SecondTechnician);
            reviewerId = reviewerUser!.Id;
            technicianId = technician!.Id;
            secondTechnicianId = secondTechnician!.Id;
            var reports = await db.FaultReports.Include(report => report.StatusHistory)
                .Where(report => report.Id == firstReportId || report.Id == secondReportId).ToListAsync();
            Assert.All(reports, report => Assert.Equal(ReportStatus.LinkedToIssue, report.StatusHistory.OrderByDescending(item => item.Id).First().Status));
            Assert.Equal(2, await db.MaintenanceIssueReportLinks.CountAsync(link => link.MaintenanceIssueId == issueId));
            Assert.Equal(reviewerId, (await db.MaintenanceIssues.SingleAsync(issue => issue.Id == issueId)).CreatedByUserId);
            var reviewRecord = await db.TriageReviews.SingleAsync(review => review.FaultReportId == firstReportId && review.Outcome == TriageReviewOutcome.AcceptedForMaintenance);
            Assert.Equal(reviewerId, reviewRecord.ReviewerId);
            Assert.Equal(TimeSpan.Zero, reviewRecord.ReviewedAtUtc.Offset);
            var pair = await db.UnrelatedReportDecisions.SingleOrDefaultAsync(decision =>
                decision.ReportIdLow == Math.Min(firstReportId, thirdReportId)
                && decision.ReportIdHigh == Math.Max(firstReportId, thirdReportId));
            Assert.Null(pair);
        }

        using (var markUnrelated = await PostFormAsync(reviewer, $"/Triage/Details/{firstReportId}", "/Triage/MarkUnrelated", new()
        {
            ["ReportId"] = firstReportId.ToString(),
            ["CandidateReportId"] = thirdReportId.ToString(),
            ["Reason"] = "The third lamp is on a separate circuit and needs separate work."
        }))
        {
            Assert.Equal(HttpStatusCode.Redirect, markUnrelated.StatusCode);
        }

        using (var issuePage = await reviewer.GetAsync($"/Triage/Issue/{issueId}"))
        {
            string issueHtml = await issuePage.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, issuePage.StatusCode);
            Assert.Contains(firstReportId.ToString(), issueHtml);
            Assert.Contains(secondReference, issueHtml);
            Assert.Contains("Priority history", issueHtml);
            Assert.Contains("Assignment history", issueHtml);
        }

        string ordinaryId;
        using (var scope = factory.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<CampusFixUser>>();
            ordinaryId = (await manager.FindByEmailAsync(TestData.Other))!.Id;
        }

        using (var invalidAssignment = await PostFormAsync(reviewer, $"/Triage/Issue/{issueId}", "/Triage/Assign", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["TechnicianId"] = ordinaryId,
            ["Reason"] = "This ordinary reporter must not be assignable."
        }))
        {
            Assert.Equal(HttpStatusCode.OK, invalidAssignment.StatusCode);
            Assert.Contains("Technician role", await invalidAssignment.Content.ReadAsStringAsync());
        }

        using (var firstAssignment = await PostFormAsync(reviewer, $"/Triage/Issue/{issueId}", "/Triage/Assign", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["TechnicianId"] = technicianId,
            ["Reason"] = "Assign to the technician who covers this building."
        }))
        {
            Assert.Equal(HttpStatusCode.Redirect, firstAssignment.StatusCode);
        }

        using (var reassignment = await PostFormAsync(reviewer, $"/Triage/Issue/{issueId}", "/Triage/Assign", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["TechnicianId"] = secondTechnicianId,
            ["Reason"] = "Reassign because the first technician is unavailable."
        }))
        {
            Assert.Equal(HttpStatusCode.Redirect, reassignment.StatusCode);
        }

        using (var priorityChange = await PostFormAsync(reviewer, $"/Triage/Issue/{issueId}", "/Triage/SetPriority", new()
        {
            ["IssueId"] = issueId.ToString(),
            ["PriorityCode"] = "elevated",
            ["Reason"] = "Increase priority because the disruption now affects several rooms."
        }))
        {
            Assert.Equal(HttpStatusCode.Redirect, priorityChange.StatusCode);
        }

        using (var csrfPage = await reviewer.GetAsync($"/Triage/Issue/{issueId}"))
        using (var csrf = await reviewer.PostAsync("/Triage/SetPriority", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["IssueId"] = issueId.ToString(),
            ["PriorityCode"] = "routine",
            ["Reason"] = "No token request must be rejected."
        })))
        {
            Assert.Equal(HttpStatusCode.OK, csrfPage.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
        }

        using (var ownerDetailResponse = await reporter.GetAsync($"/Reports/Details/{firstReportId}"))
        {
            string reporterHtml = await ownerDetailResponse.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, ownerDetailResponse.StatusCode);
            Assert.Contains("LinkedToIssue", reporterHtml);
            Assert.Contains("Status history", reporterHtml);
        }

        using (var ordinaryTriageDetails = await ordinary.GetAsync($"/Triage/Details/{firstReportId}"))
        {
            Assert.Equal(HttpStatusCode.Redirect, ordinaryTriageDetails.StatusCode);
            Assert.Contains("AccessDenied", ordinaryTriageDetails.Headers.Location!.ToString());
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
            var issue = await db.MaintenanceIssues.Include(item => item.AssignmentHistory).Include(item => item.PriorityHistory)
                .SingleAsync(item => item.Id == issueId);
            Assert.StartsWith("CFI-2026-", issue.Reference);
            Assert.Equal("elevated", issue.PriorityCode);
            Assert.Equal(secondTechnicianId, issue.CurrentAssigneeId);
            Assert.Equal(2, issue.AssignmentHistory.Count);
            Assert.Null(issue.AssignmentHistory.OrderBy(item => item.Id).First().PreviousTechnicianId);
            Assert.Equal(technicianId, issue.AssignmentHistory.OrderBy(item => item.Id).Last().PreviousTechnicianId);
            Assert.Equal(reviewerId, issue.AssignmentHistory.OrderBy(item => item.Id).Last().AssignedByUserId);
            Assert.All(issue.AssignmentHistory, item => Assert.Equal(TimeSpan.Zero, item.AssignedAtUtc.Offset));
            Assert.Equal(2, issue.PriorityHistory.Count);
            Assert.Equal(reviewerId, issue.PriorityHistory.OrderBy(item => item.Id).Last().ChangedByUserId);
            var pair = await db.UnrelatedReportDecisions.SingleAsync(decision =>
                decision.ReportIdLow == Math.Min(firstReportId, thirdReportId)
                && decision.ReportIdHigh == Math.Max(firstReportId, thirdReportId));
            Assert.Equal(reviewerId, pair.ReviewerId);
            Assert.Equal(TimeSpan.Zero, pair.DecidedAtUtc.Offset);
        }

        var firstReviewDetails = await GetTriageDetailsAsync(reviewer, firstReportId);
        Assert.DoesNotContain(firstReviewDetails.Candidates, item => item.ReportId == thirdReportId);
        Assert.DoesNotContain(firstReviewDetails.Candidates, item => item.ReportId == firstReportId);
        var candidateDetails = await GetTriageDetailsAsync(reviewer, thirdReportId);
        Assert.DoesNotContain(candidateDetails.Candidates, item => item.ReportId == firstReportId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
            var issue = await db.MaintenanceIssues.SingleAsync(item => item.Id == issueId);
            var duplicate = new MaintenanceIssue(issue.Reference, "Duplicate reference probe", "routine", "Unique index verification reason", reviewerId, DateTimeOffset.UtcNow);
            db.MaintenanceIssues.Add(duplicate);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    private HttpClient NewClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    private async Task<long> CreateReportAsync(HttpClient reporter, string description)
    {
        using var formPage = await reporter.GetAsync("/Reports/Create");
        var fields = await ReportingWorkflowTests.ReadFormAsync(formPage);
        fields["CampusId"] = factory.CampusId;
        fields["LocationId"] = factory.LocationId;
        fields["FaultCategoryId"] = factory.CategoryId;
        fields["Description"] = description;
        using var response = await reporter.PostAsync("/Reports/Create", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        string reference = Regex.Match(response.Headers.Location!.ToString(), "CF-2026-[A-Z2-9]+").Value;
        Assert.NotEmpty(reference);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        return await db.FaultReports.Where(report => report.Reference == reference).Select(report => report.Id).SingleAsync();
    }

    private async Task<string> GetReferenceAsync(long reportId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        return await db.FaultReports.Where(report => report.Id == reportId).Select(report => report.Reference).SingleAsync();
    }

    private async Task<TriageReportDetails> GetTriageDetailsAsync(HttpClient reviewer, long reportId)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ITriageService>();
        return (await service.GetReportAsync(reportId, CancellationToken.None))!;
    }

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string pageUrl,
        string postUrl,
        Dictionary<string, string> fields)
    {
        using var page = await client.GetAsync(pageUrl);
        string html = await page.Content.ReadAsStringAsync();
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(token.Success, "Antiforgery token field was missing from the triage form.");
        fields["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value);
        return await client.PostAsync(postUrl, new FormUrlEncodedContent(fields));
    }
}
