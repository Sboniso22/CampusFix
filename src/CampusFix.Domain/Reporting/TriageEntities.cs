using CampusFix.Domain.Common;

namespace CampusFix.Domain.Reporting;

public enum TriageReviewOutcome
{
    AcceptedForMaintenance = 1,
    NeedsFollowUp = 2,
    NoMaintenanceAction = 3,
    LinkedToIssue = 4,
    CandidateMarkedUnrelated = 5
}

public sealed class TriageReview
{
    private TriageReview() { }

    public TriageReview(
        FaultReport report,
        TriageReviewOutcome outcome,
        string reason,
        string reviewerId,
        DateTimeOffset reviewedAtUtc)
    {
        FaultReport = report;
        Outcome = outcome;
        Reason = reason;
        ReviewerId = reviewerId;
        ReviewedAtUtc = reviewedAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }
    public long FaultReportId { get; private set; }
    public FaultReport FaultReport { get; private set; } = null!;
    public TriageReviewOutcome Outcome { get; private set; }
    public string Reason { get; private set; } = "";
    public string ReviewerId { get; private set; } = "";
    public DateTimeOffset ReviewedAtUtc { get; private set; }
}

public sealed class MaintenanceIssue : IAuditableEntity
{
    private MaintenanceIssue() { }

    public MaintenanceIssue(
        string reference,
        string title,
        string priorityCode,
        string priorityReason,
        string createdByUserId,
        DateTimeOffset createdAtUtc)
    {
        Reference = reference;
        Title = title;
        PriorityCode = priorityCode;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        ConcurrencyToken = Guid.NewGuid();
        PriorityHistory.Add(new IssuePriorityHistory(this, null, priorityCode, createdByUserId, priorityReason, createdAtUtc));
    }

    public long Id { get; private set; }
    public string Reference { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string PriorityCode { get; private set; } = "";
    public MaintenanceWorkStatus WorkStatus { get; private set; } = MaintenanceWorkStatus.Assigned;
    public string CreatedByUserId { get; private set; } = "";
    public string? CurrentAssigneeId { get; private set; }
    public string? AssignedByUserId { get; private set; }
    public DateTimeOffset? AssignedAtUtc { get; private set; }
    public Guid ConcurrencyToken { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
    public ICollection<MaintenanceIssueReportLink> Reports { get; private set; } = new List<MaintenanceIssueReportLink>();
    public ICollection<IssueAssignmentHistory> AssignmentHistory { get; private set; } = new List<IssueAssignmentHistory>();
    public ICollection<IssuePriorityHistory> PriorityHistory { get; private set; } = new List<IssuePriorityHistory>();
    public ICollection<WorkActivity> WorkActivities { get; private set; } = new List<WorkActivity>();
    public ICollection<CompletionSubmission> CompletionSubmissions { get; private set; } = new List<CompletionSubmission>();

    public void ChangePriority(string priorityCode, string actorId, string reason, DateTimeOffset changedAtUtc)
    {
        if (string.Equals(PriorityCode, priorityCode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The selected priority is already assigned.");
        }

        PriorityHistory.Add(new IssuePriorityHistory(this, PriorityCode, priorityCode, actorId, reason, changedAtUtc));
        PriorityCode = priorityCode;
        ConcurrencyToken = Guid.NewGuid();
    }

    public void Assign(string technicianId, string actorId, string reason, DateTimeOffset assignedAtUtc)
    {
        if (string.Equals(CurrentAssigneeId, technicianId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("This technician is already assigned to the issue.");
        }

        AssignmentHistory.Add(new IssueAssignmentHistory(this, CurrentAssigneeId, technicianId, actorId, reason, assignedAtUtc));
        CurrentAssigneeId = technicianId;
        AssignedByUserId = actorId;
        AssignedAtUtc = assignedAtUtc.ToUniversalTime();
        ConcurrencyToken = Guid.NewGuid();
    }

    public void StartWork(string actorId, DateTimeOffset atUtc)
    {
        EnsureStatus(MaintenanceWorkStatus.Assigned, "Only newly assigned work can be started.");
        WorkStatus = MaintenanceWorkStatus.InProgress;
        AddActivity(WorkActivityType.WorkStarted, "Work started.", actorId, atUtc);
    }

    public void RecordProgress(string details, string actorId, DateTimeOffset atUtc)
    {
        EnsureStatus(MaintenanceWorkStatus.InProgress, "Progress can only be updated while work is active.");
        AddActivity(WorkActivityType.ProgressUpdated, details, actorId, atUtc);
    }

    public void BlockWork(string reason, string actorId, DateTimeOffset atUtc)
    {
        EnsureStatus(MaintenanceWorkStatus.InProgress, "Only active work can be blocked.");
        WorkStatus = MaintenanceWorkStatus.Blocked;
        AddActivity(WorkActivityType.WorkBlocked, reason, actorId, atUtc);
    }

    public void ResumeWork(string details, string actorId, DateTimeOffset atUtc)
    {
        EnsureStatus(MaintenanceWorkStatus.Blocked, "Only blocked work can be resumed.");
        WorkStatus = MaintenanceWorkStatus.InProgress;
        AddActivity(WorkActivityType.WorkResumed, details, actorId, atUtc);
    }

    public CompletionSubmission SubmitCompletion(
        string workPerformed,
        string description,
        string notes,
        string actorId,
        DateTimeOffset atUtc)
    {
        EnsureStatus(MaintenanceWorkStatus.InProgress, "Only active work can be submitted for verification.");
        var submission = new CompletionSubmission(this, workPerformed, description, notes, actorId, atUtc);
        CompletionSubmissions.Add(submission);
        WorkStatus = MaintenanceWorkStatus.PendingVerification;
        AddActivity(WorkActivityType.CompletionSubmitted, description, actorId, atUtc);
        return submission;
    }

    public void VerifyCompletion(
        CompletionSubmission submission,
        CompletionVerificationOutcome outcome,
        string comments,
        string verifierId,
        DateTimeOffset verifiedAtUtc)
    {
        EnsureStatus(MaintenanceWorkStatus.PendingVerification, "This issue is not awaiting verification.");
        if (!CompletionSubmissions.Contains(submission))
        {
            throw new InvalidOperationException("The completion submission does not belong to this issue.");
        }

        if (submission.SubmittedByUserId == verifierId)
        {
            throw new InvalidOperationException("The technician who submitted this completion cannot verify it.");
        }

        if (outcome == CompletionVerificationOutcome.Approved)
        {
            WorkStatus = MaintenanceWorkStatus.Completed;
            AddActivity(WorkActivityType.VerificationApproved, comments, verifierId, verifiedAtUtc);
        }
        else if (outcome == CompletionVerificationOutcome.ReturnedForWork)
        {
            WorkStatus = MaintenanceWorkStatus.InProgress;
            AddActivity(WorkActivityType.CompletionReturned, comments, verifierId, verifiedAtUtc);
        }
        else
        {
            throw new InvalidOperationException("Choose a valid verification outcome.");
        }

        submission.Verifications.Add(new CompletionVerification(submission, outcome, verifierId, comments, verifiedAtUtc));
        ConcurrencyToken = Guid.NewGuid();
    }

    private void AddActivity(WorkActivityType type, string details, string actorId, DateTimeOffset atUtc)
    {
        WorkActivities.Add(new WorkActivity(this, type, details, actorId, atUtc));
        ConcurrencyToken = Guid.NewGuid();
    }

    private void EnsureStatus(MaintenanceWorkStatus expected, string message)
    {
        if (WorkStatus != expected)
        {
            throw new InvalidOperationException(message);
        }
    }
}

public sealed class MaintenanceIssueReportLink
{
    private MaintenanceIssueReportLink() { }

    public MaintenanceIssueReportLink(
        MaintenanceIssue issue,
        FaultReport report,
        string linkedByUserId,
        DateTimeOffset linkedAtUtc,
        string reason)
    {
        MaintenanceIssue = issue;
        FaultReport = report;
        LinkedByUserId = linkedByUserId;
        LinkedAtUtc = linkedAtUtc.ToUniversalTime();
        Reason = reason;
    }

    public long Id { get; private set; }
    public long MaintenanceIssueId { get; private set; }
    public MaintenanceIssue MaintenanceIssue { get; private set; } = null!;
    public long FaultReportId { get; private set; }
    public FaultReport FaultReport { get; private set; } = null!;
    public string LinkedByUserId { get; private set; } = "";
    public DateTimeOffset LinkedAtUtc { get; private set; }
    public string Reason { get; private set; } = "";
}

public sealed class UnrelatedReportDecision
{
    private UnrelatedReportDecision() { }

    public UnrelatedReportDecision(long firstReportId, long secondReportId, string reviewerId, string reason, DateTimeOffset decidedAtUtc)
    {
        if (firstReportId <= 0 || secondReportId <= 0 || firstReportId == secondReportId)
        {
            throw new ArgumentException("Two distinct persisted report identifiers are required.");
        }

        (ReportIdLow, ReportIdHigh) = firstReportId < secondReportId
            ? (firstReportId, secondReportId)
            : (secondReportId, firstReportId);
        ReviewerId = reviewerId;
        Reason = reason;
        DecidedAtUtc = decidedAtUtc.ToUniversalTime();
    }

    public long ReportIdLow { get; private set; }
    public long ReportIdHigh { get; private set; }
    public string ReviewerId { get; private set; } = "";
    public string Reason { get; private set; } = "";
    public DateTimeOffset DecidedAtUtc { get; private set; }
}

public sealed class IssueAssignmentHistory
{
    private IssueAssignmentHistory() { }

    public IssueAssignmentHistory(
        MaintenanceIssue issue,
        string? previousTechnicianId,
        string newTechnicianId,
        string assignedByUserId,
        string reason,
        DateTimeOffset assignedAtUtc)
    {
        MaintenanceIssue = issue;
        PreviousTechnicianId = previousTechnicianId;
        NewTechnicianId = newTechnicianId;
        AssignedByUserId = assignedByUserId;
        Reason = reason;
        AssignedAtUtc = assignedAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }
    public long MaintenanceIssueId { get; private set; }
    public MaintenanceIssue MaintenanceIssue { get; private set; } = null!;
    public string? PreviousTechnicianId { get; private set; }
    public string NewTechnicianId { get; private set; } = "";
    public string AssignedByUserId { get; private set; } = "";
    public string Reason { get; private set; } = "";
    public DateTimeOffset AssignedAtUtc { get; private set; }
}

public sealed class IssuePriorityHistory
{
    private IssuePriorityHistory() { }

    public IssuePriorityHistory(
        MaintenanceIssue issue,
        string? previousPriorityCode,
        string newPriorityCode,
        string changedByUserId,
        string reason,
        DateTimeOffset changedAtUtc)
    {
        MaintenanceIssue = issue;
        PreviousPriorityCode = previousPriorityCode;
        NewPriorityCode = newPriorityCode;
        ChangedByUserId = changedByUserId;
        Reason = reason;
        ChangedAtUtc = changedAtUtc.ToUniversalTime();
    }

    public long Id { get; private set; }
    public long MaintenanceIssueId { get; private set; }
    public MaintenanceIssue MaintenanceIssue { get; private set; } = null!;
    public string? PreviousPriorityCode { get; private set; }
    public string NewPriorityCode { get; private set; } = "";
    public string ChangedByUserId { get; private set; } = "";
    public string Reason { get; private set; } = "";
    public DateTimeOffset ChangedAtUtc { get; private set; }
}
