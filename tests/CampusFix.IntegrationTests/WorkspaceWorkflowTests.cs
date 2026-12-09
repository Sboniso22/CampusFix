using CampusFix.Application.Notifications;
using CampusFix.Application.Reporting;
using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusFix.IntegrationTests;

public sealed class WorkspaceWorkflowTests(ReportingWebApplicationFactory factory) : IClassFixture<ReportingWebApplicationFactory>
{
    [Fact]
    public async Task ReviewCreatesReporterNotificationAndOnlyOwnerCanReadIt()
    {
        await factory.InitializeDatabaseAsync();
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider;
        var users = provider.GetRequiredService<UserManager<CampusFixUser>>();
        string reporter = (await users.FindByEmailAsync(TestData.Reporter))!.Id;
        string other = (await users.FindByEmailAsync(TestData.Other))!.Id;
        string reviewer = (await users.FindByEmailAsync(TestData.Reviewer))!.Id;
        var reports = provider.GetRequiredService<IReportService>();
        string reference = await reports.CreateAsync(new CreateReportCommand(reporter,
            int.Parse(factory.CampusId), int.Parse(factory.LocationId), int.Parse(factory.CategoryId),
            "Synthetic report for M8 notification verification."), CancellationToken.None);
        var db = provider.GetRequiredService<CampusFixDbContext>();
        long reportId = await db.FaultReports.Where(x => x.Reference == reference).Select(x => x.Id).SingleAsync();
        await provider.GetRequiredService<ITriageService>().RecordReviewAsync(new RecordReviewCommand(
            reportId, TriageReviewOutcome.AcceptedForMaintenance, "Synthetic review decision.", reviewer), CancellationToken.None);

        var workspace = provider.GetRequiredService<IWorkspaceService>();
        var notifications = await workspace.GetNotificationsAsync(reporter, CancellationToken.None);
        var notification = Assert.Single(notifications);
        Assert.Equal("ReportReviewed", notification.Kind);
        Assert.Equal(reportId, notification.ReportId);
        Assert.DoesNotContain("Synthetic review decision", notification.Message);
        Assert.False(await workspace.MarkReadAsync(notification.Id, other, CancellationToken.None));
        Assert.True(await workspace.MarkReadAsync(notification.Id, reporter, CancellationToken.None));
        Assert.Equal(0, await workspace.GetUnreadCountAsync(reporter, CancellationToken.None));
    }

    [Fact]
    public async Task DashboardReturnsOnlyOwnReportsAndRoleScopedOperationsData()
    {
        await factory.InitializeDatabaseAsync();
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider;
        var users = provider.GetRequiredService<UserManager<CampusFixUser>>();
        string reporter = (await users.FindByEmailAsync(TestData.Reporter))!.Id;
        string reviewer = (await users.FindByEmailAsync(TestData.Reviewer))!.Id;
        var reports = provider.GetRequiredService<IReportService>();
        await reports.CreateAsync(new CreateReportCommand(reporter, int.Parse(factory.CampusId), int.Parse(factory.LocationId),
            int.Parse(factory.CategoryId), "Synthetic private reporter dashboard item."), CancellationToken.None);
        var workspace = provider.GetRequiredService<IWorkspaceService>();
        var reporterView = await workspace.GetDashboardAsync(reporter, false, false, CancellationToken.None);
        Assert.Null(reporterView.OpenIssues);
        var ownedIds = await provider.GetRequiredService<CampusFixDbContext>().FaultReports.AsNoTracking()
            .Where(item => item.ReporterId == reporter).Select(item => item.Id).ToArrayAsync();
        Assert.NotEmpty(reporterView.Reports);
        Assert.All(reporterView.Reports, item => Assert.Contains(item.Id, ownedIds));
        var reviewerView = await workspace.GetDashboardAsync(reviewer, true, false, CancellationToken.None);
        Assert.NotNull(reviewerView.OpenIssues);
        Assert.Empty(reviewerView.Reports);
    }
}
