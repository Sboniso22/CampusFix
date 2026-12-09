using CampusFix.Application.Notifications;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusFix.Infrastructure.Reporting;

public sealed class WorkspaceService(CampusFixDbContext db, TimeProvider clock) : IWorkspaceService
{
    public async Task<DashboardData> GetDashboardAsync(string userId, bool reviewer, bool technician, CancellationToken cancellationToken)
    {
        int? open = null, awaitingReview = null, awaitingAssignment = null, blocked = null, awaitingVerification = null;
        IReadOnlyList<DashboardIssueItem> recent = [], assigned = [];
        if (reviewer)
        {
            open = await db.MaintenanceIssues.CountAsync(x => x.WorkStatus != MaintenanceWorkStatus.Completed, cancellationToken);
            awaitingReview = await db.FaultReports.CountAsync(x => x.StatusHistory.OrderByDescending(s => s.Id).Select(s => s.Status).FirstOrDefault() == ReportStatus.Submitted, cancellationToken);
            awaitingAssignment = await db.MaintenanceIssues.CountAsync(x => x.WorkStatus == MaintenanceWorkStatus.Assigned && x.CurrentAssigneeId == null, cancellationToken);
            blocked = await db.MaintenanceIssues.CountAsync(x => x.WorkStatus == MaintenanceWorkStatus.Blocked, cancellationToken);
            awaitingVerification = await db.MaintenanceIssues.CountAsync(x => x.WorkStatus == MaintenanceWorkStatus.PendingVerification, cancellationToken);
            var rows = await db.MaintenanceIssues.AsNoTracking().OrderByDescending(x => x.Id).Take(100)
                .Select(x => new { x.Id, x.Reference, x.Title, x.WorkStatus, x.PriorityCode, x.CurrentAssigneeId, Updated = x.UpdatedAtUtc ?? x.CreatedAtUtc }).ToListAsync(cancellationToken);
            var ids = rows.Where(x => x.CurrentAssigneeId != null).Select(x => x.CurrentAssigneeId!).Distinct().ToArray();
            var names = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.UserName ?? u.Id, cancellationToken);
            recent = rows.Select(x => new DashboardIssueItem(x.Id, x.Reference, x.Title, x.WorkStatus.ToString(), x.PriorityCode,
                x.CurrentAssigneeId == null ? null : names.GetValueOrDefault(x.CurrentAssigneeId, "Former user"), x.Updated))
                .OrderByDescending(x => x.UpdatedAtUtc).Take(6).ToArray();
        }
        if (technician)
        {
            assigned = await db.MaintenanceIssues.AsNoTracking().Where(x => x.CurrentAssigneeId == userId)
                .OrderByDescending(x => x.Id).Take(100)
                .Select(x => new DashboardIssueItem(x.Id, x.Reference, x.Title, x.WorkStatus.ToString(), x.PriorityCode, null, x.UpdatedAtUtc ?? x.CreatedAtUtc))
                .ToListAsync(cancellationToken);
            assigned = assigned.OrderByDescending(x => x.UpdatedAtUtc).Take(8).ToArray();
        }
        var reports = await db.FaultReports.AsNoTracking().Where(x => x.ReporterId == userId).OrderByDescending(x => x.Id).Take(8)
            .Select(x => new DashboardReportItem(x.Id, x.Reference,
                x.StatusHistory.OrderByDescending(s => s.Id).Select(s => s.Status.ToString()).FirstOrDefault() ?? "Submitted",
                x.Location.Name,
                x.StatusHistory.OrderByDescending(s => s.Id).Select(s => (DateTimeOffset?)s.ChangedAtUtc).FirstOrDefault() ?? x.SubmittedAtUtc))
            .ToListAsync(cancellationToken);
        return new(open, awaitingReview, awaitingAssignment, blocked, awaitingVerification, recent, assigned, reports);
    }

    public async Task<IReadOnlyList<NotificationItem>> GetNotificationsAsync(string userId, CancellationToken cancellationToken)
    {
        var items = await db.InAppNotifications.AsNoTracking().Where(x => x.RecipientId == userId)
            .Select(x => new NotificationItem(x.Id, x.Kind, x.Title, x.Message, x.CreatedAtUtc, x.ReadAtUtc != null, x.FaultReportId, x.MaintenanceIssueId))
            .ToListAsync(cancellationToken);
        return items.OrderBy(x => x.IsRead).ThenByDescending(x => x.CreatedAtUtc).Take(100).ToArray();
    }

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken) =>
        db.InAppNotifications.CountAsync(x => x.RecipientId == userId && x.ReadAtUtc == null, cancellationToken);

    public async Task<bool> MarkReadAsync(long id, string userId, CancellationToken cancellationToken)
    {
        var item = await db.InAppNotifications.SingleOrDefaultAsync(x => x.Id == id && x.RecipientId == userId, cancellationToken);
        if (item is null) return false;
        item.MarkRead(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
