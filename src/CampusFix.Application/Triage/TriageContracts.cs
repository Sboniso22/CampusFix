using CampusFix.Application.Reporting;
using CampusFix.Domain.Reporting;

namespace CampusFix.Application.Triage;

public static class TriageRoles
{
    public const string Reviewer = "TriageReviewer";
    public const string Technician = "Technician";
    public const string Administrator = "Administrator";
    public const string ReviewerPolicy = "TriageReviewer";
}

public sealed class TriageOptions
{
    public const string SectionName = "Triage";
    public List<TriagePriorityOption> Priorities { get; set; } = [];
}

public sealed class TriagePriorityOption
{
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public string Guidance { get; set; } = "";
}

public sealed record TriageQueueFilter(int? CampusId, int? CategoryId, string? Status, string? PriorityCode);

public sealed record TriageQueueItem(
    long ReportId,
    string Reference,
    string Campus,
    string Location,
    string Category,
    DateTimeOffset SubmittedAtUtc,
    string Status,
    string? PriorityCode,
    string? PriorityLabel,
    string? IssueReference,
    string? CurrentAssignee);

public sealed record RelatedReportCandidate(
    long ReportId,
    string Reference,
    string Campus,
    string Location,
    string Category,
    DateTimeOffset SubmittedAtUtc,
    string Status,
    string? IssueReference,
    long? IssueId,
    IReadOnlyList<string> MatchingSignals);

public sealed record TriageReviewItem(
    string Outcome,
    string Reason,
    string Reviewer,
    DateTimeOffset ReviewedAtUtc);

public sealed record TriageReportDetails(
    ReportDetails Report,
    long? IssueId,
    string? IssueReference,
    string? PriorityCode,
    string? PriorityLabel,
    string? CurrentAssignee,
    IReadOnlyList<TriageReviewItem> Reviews,
    IReadOnlyList<RelatedReportCandidate> Candidates);

public sealed record TriageIssueOption(long Id, string Reference, string Title, string PriorityLabel);

public sealed record TechnicianOption(string Id, string UserName);

public sealed record TriageIssueReportItem(long ReportId, string Reference, string Location, string Category, DateTimeOffset SubmittedAtUtc);

public sealed record TriageAssignmentHistoryItem(
    string? PreviousTechnician,
    string NewTechnician,
    string AssignedBy,
    string Reason,
    DateTimeOffset AssignedAtUtc);

public sealed record TriagePriorityHistoryItem(
    string? PreviousPriority,
    string NewPriority,
    string ChangedBy,
    string Reason,
    DateTimeOffset ChangedAtUtc);

public sealed record TriageIssueDetails(
    long Id,
    string Reference,
    string Title,
    string PriorityCode,
    string PriorityLabel,
    string PriorityGuidance,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc,
    string? CurrentAssignee,
    IReadOnlyList<TriageIssueReportItem> Reports,
    IReadOnlyList<TriageAssignmentHistoryItem> AssignmentHistory,
    IReadOnlyList<TriagePriorityHistoryItem> PriorityHistory);

public sealed record RecordReviewCommand(long ReportId, TriageReviewOutcome Outcome, string Reason, string ReviewerId);

public sealed record CreateMaintenanceIssueCommand(long ReportId, string Title, string PriorityCode, string Reason, string ActorId);

public sealed record LinkReportCommand(long ReportId, long IssueId, string Reason, string ActorId);

public sealed record MarkUnrelatedCommand(long ReportId, long CandidateReportId, string Reason, string ActorId);

public sealed record SetIssuePriorityCommand(long IssueId, string PriorityCode, string Reason, string ActorId);

public sealed record AssignIssueCommand(long IssueId, string TechnicianId, string Reason, string ActorId);

public interface ITriageService
{
    IReadOnlyList<TriagePriorityOption> GetPriorities();

    Task<IReadOnlyList<TriageQueueItem>> GetQueueAsync(TriageQueueFilter filter, CancellationToken cancellationToken);

    Task<TriageReportDetails?> GetReportAsync(long reportId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TriageIssueOption>> GetIssuesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<TechnicianOption>> GetTechniciansAsync(CancellationToken cancellationToken);

    Task<long> CreateIssueAsync(CreateMaintenanceIssueCommand command, CancellationToken cancellationToken);

    Task LinkReportAsync(LinkReportCommand command, CancellationToken cancellationToken);

    Task RecordReviewAsync(RecordReviewCommand command, CancellationToken cancellationToken);

    Task MarkUnrelatedAsync(MarkUnrelatedCommand command, CancellationToken cancellationToken);

    Task<TriageIssueDetails?> GetIssueAsync(long issueId, CancellationToken cancellationToken);

    Task SetPriorityAsync(SetIssuePriorityCommand command, CancellationToken cancellationToken);

    Task AssignAsync(AssignIssueCommand command, CancellationToken cancellationToken);
}

public sealed class TriageValidationException(string message) : Exception(message);

public sealed class TriageConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
