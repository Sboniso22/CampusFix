using System.ComponentModel.DataAnnotations;
using CampusFix.Application.Triage;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusFix.Web.Models.Triage;

public sealed class TriageIndexViewModel
{
    public IReadOnlyList<TriageQueueItem> Items { get; init; } = [];
    public IReadOnlyList<SelectListItem> Campuses { get; init; } = [];
    public IReadOnlyList<SelectListItem> Categories { get; init; } = [];
    public IReadOnlyList<SelectListItem> Statuses { get; init; } = [];
    public IReadOnlyList<SelectListItem> Priorities { get; init; } = [];
    public int? CampusId { get; init; }
    public int? CategoryId { get; init; }
    public string? Status { get; init; }
    public string? PriorityCode { get; init; }
}

public sealed class TriageReportViewModel
{
    public TriageReportDetails Item { get; init; } = null!;
    public IReadOnlyList<SelectListItem> Issues { get; init; } = [];
    public IReadOnlyList<SelectListItem> Priorities { get; init; } = [];
    public IReadOnlyList<SelectListItem> Outcomes { get; init; } = [];
}

public sealed class TriageIssueViewModel
{
    public TriageIssueDetails Item { get; init; } = null!;
    public IReadOnlyList<SelectListItem> Priorities { get; init; } = [];
    public IReadOnlyList<SelectListItem> Technicians { get; init; } = [];
}

public sealed class ReviewInputModel
{
    [Range(1, long.MaxValue)] public long ReportId { get; set; }
    [Required] public string Outcome { get; set; } = "";
    [Required, StringLength(1000, MinimumLength = 5)] public string Reason { get; set; } = "";
}

public sealed class CreateIssueInputModel
{
    [Range(1, long.MaxValue)] public long ReportId { get; set; }
    [Required, StringLength(180, MinimumLength = 5)] public string Title { get; set; } = "";
    [Required] public string PriorityCode { get; set; } = "";
    [Required, StringLength(1000, MinimumLength = 5)] public string Reason { get; set; } = "";
}

public sealed class LinkReportInputModel
{
    [Range(1, long.MaxValue)] public long ReportId { get; set; }
    [Range(1, long.MaxValue)] public long IssueId { get; set; }
    [Required, StringLength(1000, MinimumLength = 5)] public string Reason { get; set; } = "";
}

public sealed class MarkUnrelatedInputModel
{
    [Range(1, long.MaxValue)] public long ReportId { get; set; }
    [Range(1, long.MaxValue)] public long CandidateReportId { get; set; }
    [Required, StringLength(1000, MinimumLength = 5)] public string Reason { get; set; } = "";
}

public sealed class SetPriorityInputModel
{
    [Range(1, long.MaxValue)] public long IssueId { get; set; }
    [Required] public string PriorityCode { get; set; } = "";
    [Required, StringLength(1000, MinimumLength = 5)] public string Reason { get; set; } = "";
}

public sealed class AssignIssueInputModel
{
    [Range(1, long.MaxValue)] public long IssueId { get; set; }
    [Required] public string TechnicianId { get; set; } = "";
    [Required, StringLength(1000, MinimumLength = 5)] public string Reason { get; set; } = "";
}
