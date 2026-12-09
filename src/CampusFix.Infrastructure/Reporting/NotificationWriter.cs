using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusFix.Infrastructure.Reporting;

public sealed class NotificationWriter(CampusFixDbContext db, TimeProvider clock, RoleManager<IdentityRole> roles)
{
    public void Add(string? recipient, string kind, string title, string message, long? reportId = null, long? issueId = null)
    {
        if (!string.IsNullOrWhiteSpace(recipient))
            db.InAppNotifications.Add(new InAppNotification(recipient, kind, title, message, clock.GetUtcNow(), reportId, issueId));
    }

    public async Task ReportOwnerAsync(long reportId, string kind, string title, string message, long? issueId, CancellationToken ct)
    {
        var report = await db.FaultReports.AsNoTracking().Where(x => x.Id == reportId).Select(x => new { x.ReporterId, x.Reference }).SingleOrDefaultAsync(ct);
        if (report != null) Add(report.ReporterId, kind, title, $"Report {report.Reference}: {message}", reportId, issueId);
    }

    public async Task ReportOwnersForIssueAsync(long issueId, string kind, string title, string message, CancellationToken ct)
    {
        var rows = await db.MaintenanceIssueReportLinks.AsNoTracking().Where(x => x.MaintenanceIssueId == issueId)
            .Select(x => new { x.FaultReport.ReporterId, x.FaultReport.Reference, x.FaultReportId }).ToListAsync(ct);
        foreach (var row in rows.DistinctBy(x => x.ReporterId)) Add(row.ReporterId, kind, title, $"Report {row.Reference}: {message}", row.FaultReportId);
    }

    public async Task ReviewersAsync(string kind, string title, string message, long issueId, CancellationToken ct)
    {
        string[] roleIds = await roles.Roles.Where(x => x.Name == "TriageReviewer" || x.Name == "Administrator")
            .Select(x => x.Id).ToArrayAsync(ct);
        if (roleIds.Length == 0) return;
        var ids = await db.UserRoles.Where(x => roleIds.Contains(x.RoleId)).Select(x => x.UserId).Distinct().ToListAsync(ct);
        foreach (var id in ids) Add(id, kind, title, message, null, issueId);
    }
}
