namespace CampusFix.Application.Notifications;

public sealed record NotificationItem(long Id, string Kind, string Title, string Message,
    DateTimeOffset CreatedAtUtc, bool IsRead, long? ReportId, long? IssueId);
public sealed record DashboardReportItem(long Id, string Reference, string Status, string Location, DateTimeOffset UpdatedAtUtc);
public sealed record DashboardIssueItem(long Id, string Reference, string Title, string Status, string Priority,
    string? Assignee, DateTimeOffset UpdatedAtUtc);
public sealed record DashboardData(int? OpenIssues, int? AwaitingReview, int? AwaitingAssignment,
    int? BlockedIssues, int? AwaitingVerification, IReadOnlyList<DashboardIssueItem> RecentIssues,
    IReadOnlyList<DashboardIssueItem> TechnicianWork, IReadOnlyList<DashboardReportItem> Reports);

public interface IWorkspaceService
{
    Task<DashboardData> GetDashboardAsync(string userId, bool reviewer, bool technician, CancellationToken cancellationToken);
    Task<IReadOnlyList<NotificationItem>> GetNotificationsAsync(string userId, CancellationToken cancellationToken);
    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken);
    Task<bool> MarkReadAsync(long id, string userId, CancellationToken cancellationToken);
}
