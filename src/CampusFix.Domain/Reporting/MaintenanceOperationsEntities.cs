namespace CampusFix.Domain.Reporting;

public enum MaintenanceWorkStatus
{
    Assigned = 0,
    InProgress = 1,
    Blocked = 2,
    PendingVerification = 3,
    Completed = 4
}

public enum WorkActivityType
{
    WorkStarted = 1,
    ProgressUpdated = 2,
    WorkBlocked = 3,
    WorkResumed = 4,
    CompletionSubmitted = 5,
    VerificationApproved = 6,
    CompletionReturned = 7
}

public enum CompletionVerificationOutcome
{
    Approved = 1,
    ReturnedForWork = 2
}

public sealed class WorkActivity
{
    private WorkActivity() { }

    internal WorkActivity(MaintenanceIssue issue, WorkActivityType type, string details, string actorId, DateTimeOffset occurredAtUtc)
    {
        MaintenanceIssue = issue;
        Type = type;
        Details = details;
        ActorId = actorId;
        OccurredAtUtc = occurredAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }
    public long MaintenanceIssueId { get; private set; }
    public MaintenanceIssue MaintenanceIssue { get; private set; } = null!;
    public WorkActivityType Type { get; private set; }
    public string Details { get; private set; } = "";
    public string ActorId { get; private set; } = "";
    public DateTimeOffset OccurredAtUtc { get; private set; }
}

public sealed class CompletionSubmission
{
    private CompletionSubmission() { }

    internal CompletionSubmission(
        MaintenanceIssue issue,
        string workPerformed,
        string description,
        string notes,
        string submittedByUserId,
        DateTimeOffset submittedAtUtc)
    {
        MaintenanceIssue = issue;
        WorkPerformed = workPerformed;
        Description = description;
        Notes = notes;
        SubmittedByUserId = submittedByUserId;
        SubmittedAtUtc = submittedAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }
    public long MaintenanceIssueId { get; private set; }
    public MaintenanceIssue MaintenanceIssue { get; private set; } = null!;
    public string WorkPerformed { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string Notes { get; private set; } = "";
    public string SubmittedByUserId { get; private set; } = "";
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public ICollection<CompletionVerification> Verifications { get; private set; } = new List<CompletionVerification>();
}

public sealed class CompletionVerification
{
    private CompletionVerification() { }

    internal CompletionVerification(
        CompletionSubmission submission,
        CompletionVerificationOutcome outcome,
        string verifierId,
        string comments,
        DateTimeOffset verifiedAtUtc)
    {
        CompletionSubmission = submission;
        Outcome = outcome;
        VerifierId = verifierId;
        Comments = comments;
        VerifiedAtUtc = verifiedAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }
    public long CompletionSubmissionId { get; private set; }
    public CompletionSubmission CompletionSubmission { get; private set; } = null!;
    public CompletionVerificationOutcome Outcome { get; private set; }
    public string VerifierId { get; private set; } = "";
    public string Comments { get; private set; } = "";
    public DateTimeOffset VerifiedAtUtc { get; private set; }
}
