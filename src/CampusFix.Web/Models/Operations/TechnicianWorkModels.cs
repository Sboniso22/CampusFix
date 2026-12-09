using System.ComponentModel.DataAnnotations;
using CampusFix.Application.Triage;

namespace CampusFix.Web.Models.Operations;

public sealed class TechnicianQueueViewModel
{
    public IReadOnlyList<WorkQueueItem> Items { get; init; } = [];
}

public sealed class TechnicianDetailsViewModel
{
    public WorkIssueDetails Item { get; init; } = null!;
    public WorkActionInputModel Action { get; init; } = new();
    public CompletionInputModel Completion { get; init; } = new();
}

public sealed class VerificationQueueViewModel
{
    public IReadOnlyList<VerificationQueueItem> Items { get; init; } = [];
}

public sealed class WorkVerificationViewModel
{
    public WorkIssueDetails Item { get; init; } = null!;
    public VerificationInputModel Decision { get; init; } = new();
}

public sealed class WorkActionInputModel
{
    [Range(1, long.MaxValue)] public long IssueId { get; set; }
    [Required, StringLength(2000, MinimumLength = 5)] public string Details { get; set; } = "";
}

public sealed class CompletionInputModel
{
    [Range(1, long.MaxValue)] public long IssueId { get; set; }
    [Required, StringLength(2000, MinimumLength = 5)] public string WorkPerformed { get; set; } = "";
    [Required, StringLength(2000, MinimumLength = 10)] public string Description { get; set; } = "";
    [StringLength(2000)] public string? Notes { get; set; }
}

public sealed class VerificationInputModel
{
    [Range(1, long.MaxValue)] public long IssueId { get; set; }
    [Range(1, long.MaxValue)] public long CompletionId { get; set; }
    [Required] public string Outcome { get; set; } = "";
    [StringLength(2000)] public string? Comments { get; set; }
}
