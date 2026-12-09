using CampusFix.Domain.Reporting;

namespace CampusFix.Application.Triage;

public sealed record WorkQueueItem(
    long IssueId,
    string Reference,
    string Title,
    string Description,
    string Status,
    string PriorityCode,
    string PriorityLabel,
    string Location,
    string Category,
    DateTimeOffset AssignedAtUtc,
    string? CurrentBlocker,
    string CurrentAssignee);

public sealed record WorkActivityItem(string Type, string Details, string Actor, DateTimeOffset OccurredAtUtc);

public sealed record CompletionSubmissionItem(
    long Id,
    string WorkPerformed,
    string Description,
    string Notes,
    string SubmittedBy,
    DateTimeOffset SubmittedAtUtc,
    string? VerificationOutcome,
    string? VerificationComments,
    string? VerifiedBy,
    DateTimeOffset? VerifiedAtUtc);

public sealed record WorkIssueDetails(
    long IssueId,
    string Reference,
    string Title,
    string Description,
    string Status,
    string PriorityLabel,
    string Location,
    string Category,
    string CurrentAssignee,
    string? CurrentBlocker,
    IReadOnlyList<WorkActivityItem> Activities,
    IReadOnlyList<CompletionSubmissionItem> Completions);

public sealed record VerificationQueueItem(long IssueId, long CompletionId, string IssueReference, string Title,
    string Location, string Category, string Technician, DateTimeOffset SubmittedAtUtc);

public sealed record WorkActivityCommand(long IssueId, string Details, string ActorId);
public sealed record CompleteWorkCommand(long IssueId, string WorkPerformed, string Description, string Notes, string ActorId);
public sealed record VerifyWorkCommand(long IssueId, long CompletionId, CompletionVerificationOutcome Outcome, string Comments, string VerifierId);

public interface ITechnicianOperationsService
{
    Task<IReadOnlyList<WorkQueueItem>> GetAssignedWorkAsync(string technicianId, CancellationToken cancellationToken);
    Task<WorkIssueDetails?> GetAssignedIssueAsync(long issueId, string technicianId, CancellationToken cancellationToken);
    Task<IReadOnlyList<WorkQueueItem>> GetBlockedWorkAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<VerificationQueueItem>> GetVerificationQueueAsync(CancellationToken cancellationToken);
    Task<WorkIssueDetails?> GetVerificationDetailsAsync(long issueId, CancellationToken cancellationToken);
    Task StartAsync(WorkActivityCommand command, CancellationToken cancellationToken);
    Task RecordProgressAsync(WorkActivityCommand command, CancellationToken cancellationToken);
    Task BlockAsync(WorkActivityCommand command, CancellationToken cancellationToken);
    Task ResumeAsync(WorkActivityCommand command, CancellationToken cancellationToken);
    Task SubmitCompletionAsync(CompleteWorkCommand command, CancellationToken cancellationToken);
    Task VerifyAsync(VerifyWorkCommand command, CancellationToken cancellationToken);
}

public sealed class WorkWorkflowException(string message) : Exception(message);
public sealed class WorkConflictException(string message, Exception? innerException = null) : Exception(message, innerException);
