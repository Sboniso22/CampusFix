namespace CampusFix.Domain.Reporting;

public sealed class InAppNotification
{
    private InAppNotification() { }

    public InAppNotification(string recipientId, string kind, string title, string message,
        DateTimeOffset createdAtUtc, long? reportId = null, long? issueId = null)
    {
        RecipientId = recipientId;
        Kind = kind;
        Title = title;
        Message = message;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        FaultReportId = reportId;
        MaintenanceIssueId = issueId;
    }

    public long Id { get; private set; }
    public string RecipientId { get; private set; } = "";
    public string Kind { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string Message { get; private set; } = "";
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }
    public long? FaultReportId { get; private set; }
    public long? MaintenanceIssueId { get; private set; }

    public void MarkRead(DateTimeOffset atUtc) => ReadAtUtc ??= atUtc.ToUniversalTime();
}
