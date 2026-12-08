using CampusFix.Domain.Common;

namespace CampusFix.Domain.Reporting;

public sealed class Campus : IAuditableEntity
{
    private Campus() { }

    public Campus(string name, string code, bool isDevelopmentSample = false)
    {
        Name = name;
        Code = code;
        IsDevelopmentSample = isDevelopmentSample;
        IsActive = true;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Code { get; private set; } = "";
    public bool IsActive { get; private set; }
    public bool IsDevelopmentSample { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
    public ICollection<Location> Locations { get; private set; } = new List<Location>();

    public void Deactivate() => IsActive = false;
}

public sealed class Location : IAuditableEntity
{
    private Location() { }

    public Location(int campusId, string name, int? parentLocationId = null, bool isDevelopmentSample = false)
    {
        CampusId = campusId;
        Name = name;
        ParentLocationId = parentLocationId;
        IsDevelopmentSample = isDevelopmentSample;
        IsActive = true;
    }

    public int Id { get; private set; }
    public int CampusId { get; private set; }
    public Campus Campus { get; private set; } = null!;
    public int? ParentLocationId { get; private set; }
    public Location? ParentLocation { get; private set; }
    public ICollection<Location> Children { get; private set; } = new List<Location>();
    public string Name { get; private set; } = "";
    public bool IsActive { get; private set; }
    public bool IsDevelopmentSample { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public void Deactivate() => IsActive = false;
}

public sealed class FaultCategory : IAuditableEntity
{
    private FaultCategory() { }

    public FaultCategory(string name, bool isDevelopmentSample = false)
    {
        Name = name;
        IsDevelopmentSample = isDevelopmentSample;
        IsActive = true;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public bool IsActive { get; private set; }
    public bool IsDevelopmentSample { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public void Deactivate() => IsActive = false;
}

public enum ReportStatus
{
    Submitted = 1,
    Triaged = 2,
    LinkedToIssue = 3
}

public sealed class FaultReport : IAuditableEntity
{
    private FaultReport() { }

    public FaultReport(
        string reference,
        string reporterId,
        int campusId,
        int locationId,
        int faultCategoryId,
        string description,
        DateTimeOffset submittedAtUtc)
    {
        Reference = reference;
        ReporterId = reporterId;
        CampusId = campusId;
        LocationId = locationId;
        FaultCategoryId = faultCategoryId;
        Description = description;
        SubmittedAtUtc = submittedAtUtc.ToUniversalTime();
        ConcurrencyToken = Guid.NewGuid();
    }

    public long Id { get; private set; }
    public string Reference { get; private set; } = "";
    public string ReporterId { get; private set; } = "";
    public int CampusId { get; private set; }
    public Campus Campus { get; private set; } = null!;
    public int LocationId { get; private set; }
    public Location Location { get; private set; } = null!;
    public int FaultCategoryId { get; private set; }
    public FaultCategory FaultCategory { get; private set; } = null!;
    public string Description { get; private set; } = "";
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public Guid ConcurrencyToken { get; private set; }
    public ICollection<ReportStatusHistory> StatusHistory { get; private set; } = new List<ReportStatusHistory>();
    public ICollection<TriageReview> TriageReviews { get; private set; } = new List<TriageReview>();
    public ICollection<MaintenanceIssueReportLink> IssueLinks { get; private set; } = new List<MaintenanceIssueReportLink>();
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public void AddInitialStatus(DateTimeOffset atUtc) =>
        StatusHistory.Add(new ReportStatusHistory(this, ReportStatus.Submitted, atUtc, ReporterId));

    public void RecordTriageReview(
        TriageReviewOutcome outcome,
        string reason,
        string reviewerId,
        DateTimeOffset reviewedAtUtc)
    {
        if (CurrentStatus() == ReportStatus.LinkedToIssue)
        {
            throw new InvalidOperationException("A report linked to a maintenance issue cannot be reviewed again.");
        }

        TriageReviews.Add(new TriageReview(this, outcome, reason, reviewerId, reviewedAtUtc));
        if (CurrentStatus() != ReportStatus.Triaged)
        {
            StatusHistory.Add(new ReportStatusHistory(this, ReportStatus.Triaged, reviewedAtUtc, reviewerId, reason));
        }

        ConcurrencyToken = Guid.NewGuid();
    }

    public void LinkToMaintenanceIssue(
        MaintenanceIssue issue,
        string reason,
        string actorId,
        DateTimeOffset linkedAtUtc)
    {
        if (IssueLinks.Count != 0 || CurrentStatus() == ReportStatus.LinkedToIssue)
        {
            throw new InvalidOperationException("This report is already linked to a maintenance issue.");
        }

        IssueLinks.Add(new MaintenanceIssueReportLink(issue, this, actorId, linkedAtUtc, reason));
        TriageReviews.Add(new TriageReview(this, TriageReviewOutcome.LinkedToIssue, reason, actorId, linkedAtUtc));
        StatusHistory.Add(new ReportStatusHistory(this, ReportStatus.LinkedToIssue, linkedAtUtc, actorId, reason));
        ConcurrencyToken = Guid.NewGuid();
    }

    public void RecordUnrelatedCandidate(string reason, string reviewerId, DateTimeOffset decidedAtUtc)
    {
        TriageReviews.Add(new TriageReview(this, TriageReviewOutcome.CandidateMarkedUnrelated, reason, reviewerId, decidedAtUtc));
        ConcurrencyToken = Guid.NewGuid();
    }

    private ReportStatus CurrentStatus() => StatusHistory
        .OrderByDescending(item => item.ChangedAtUtc)
        .ThenByDescending(item => item.Id)
        .Select(item => item.Status)
        .FirstOrDefault();
}

public sealed class ReportStatusHistory
{
    private ReportStatusHistory() { }

    internal ReportStatusHistory(
        FaultReport report,
        ReportStatus status,
        DateTimeOffset changedAtUtc,
        string changedByUserId,
        string? note = null)
    {
        FaultReport = report;
        Status = status;
        ChangedAtUtc = changedAtUtc.ToUniversalTime();
        ChangedByUserId = changedByUserId;
        Note = note;
    }

    public long Id { get; private set; }
    public long FaultReportId { get; private set; }
    public FaultReport FaultReport { get; private set; } = null!;
    public ReportStatus Status { get; private set; }
    public DateTimeOffset ChangedAtUtc { get; private set; }
    public string ChangedByUserId { get; private set; } = "";
    public string? Note { get; private set; }
}
