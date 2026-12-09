using System.Security.Claims;
using CampusFix.Application.Reporting;
using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Web.Models.Triage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusFix.Web.Controllers;

[Authorize(Policy = TriageRoles.ReviewerPolicy)]
public sealed class TriageController(ITriageService triage, IReportService reports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        int? campusId,
        int? categoryId,
        string? status,
        string? priorityCode,
        CancellationToken cancellationToken)
    {
        var campuses = await reports.GetCampusesAsync(cancellationToken);
        var categories = await reports.GetCategoriesAsync(cancellationToken);
        IReadOnlyList<TriageQueueItem> items = [];
        try
        {
            items = await triage.GetQueueAsync(new TriageQueueFilter(campusId, categoryId, status, priorityCode), cancellationToken);
        }
        catch (TriageValidationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
        }

        var priorities = triage.GetPriorities();
        return View(new TriageIndexViewModel
        {
            Items = items,
            Campuses = campuses.Select(item => new SelectListItem(item.Name, item.Id.ToString(), item.Id == campusId)).ToArray(),
            Categories = categories.Select(item => new SelectListItem(item.Name, item.Id.ToString(), item.Id == categoryId)).ToArray(),
            Statuses = Enum.GetValues<ReportStatus>().Select(item => new SelectListItem(item.ToString(), item.ToString(), item.ToString() == status)).ToArray(),
            Priorities = priorities.Select(item => new SelectListItem(item.Label, item.Code, item.Code == priorityCode)).ToArray(),
            CampusId = campusId,
            CategoryId = categoryId,
            Status = status,
            PriorityCode = priorityCode
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        var model = await BuildReportModelAsync(id, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Review(ReviewInputModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid && Enum.TryParse(model.Outcome, true, out TriageReviewOutcome outcome)
            && Enum.IsDefined(outcome) && outcome <= TriageReviewOutcome.NoMaintenanceAction)
        {
            try
            {
                await triage.RecordReviewAsync(new RecordReviewCommand(
                    model.ReportId,
                    outcome,
                    model.Reason,
                    CurrentUserId()), cancellationToken);
                TempData["TriageMessage"] = "Review decision recorded.";
                return RedirectToAction(nameof(Details), new { id = model.ReportId });
            }
            catch (TriageValidationException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (TriageConflictException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }
        else if (ModelState.IsValid)
        {
            ModelState.AddModelError(nameof(model.Outcome), "Choose a valid review outcome.");
        }

        return await RedisplayReportAsync(model.ReportId, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> CreateIssue(CreateIssueInputModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                long issueId = await triage.CreateIssueAsync(new CreateMaintenanceIssueCommand(
                    model.ReportId,
                    model.Title,
                    model.PriorityCode,
                    model.Reason,
                    CurrentUserId()), cancellationToken);
                TempData["TriageMessage"] = "Maintenance issue created and report linked.";
                return RedirectToAction(nameof(Issue), new { id = issueId });
            }
            catch (TriageValidationException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (TriageConflictException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }

        return await RedisplayReportAsync(model.ReportId, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> LinkReport(LinkReportInputModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await triage.LinkReportAsync(new LinkReportCommand(
                    model.ReportId,
                    model.IssueId,
                    model.Reason,
                    CurrentUserId()), cancellationToken);
                TempData["TriageMessage"] = "Report linked to the maintenance issue.";
                return RedirectToAction(nameof(Details), new { id = model.ReportId });
            }
            catch (TriageValidationException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (TriageConflictException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }

        return await RedisplayReportAsync(model.ReportId, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> MarkUnrelated(MarkUnrelatedInputModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await triage.MarkUnrelatedAsync(new MarkUnrelatedCommand(
                    model.ReportId,
                    model.CandidateReportId,
                    model.Reason,
                    CurrentUserId()), cancellationToken);
                TempData["TriageMessage"] = "Candidate marked unrelated and will not be suggested again for this pair.";
                return RedirectToAction(nameof(Details), new { id = model.ReportId });
            }
            catch (TriageValidationException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (TriageConflictException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }

        return await RedisplayReportAsync(model.ReportId, cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> Issue(long id, CancellationToken cancellationToken)
    {
        var model = await BuildIssueModelAsync(id, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> SetPriority(SetPriorityInputModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await triage.SetPriorityAsync(new SetIssuePriorityCommand(
                    model.IssueId,
                    model.PriorityCode,
                    model.Reason,
                    CurrentUserId()), cancellationToken);
                TempData["TriageMessage"] = "Issue priority updated.";
                return RedirectToAction(nameof(Issue), new { id = model.IssueId });
            }
            catch (TriageValidationException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (TriageConflictException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }

        return await RedisplayIssueAsync(model.IssueId, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> Assign(AssignIssueInputModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await triage.AssignAsync(new AssignIssueCommand(
                    model.IssueId,
                    model.TechnicianId,
                    model.Reason,
                    CurrentUserId()), cancellationToken);
                TempData["TriageMessage"] = "Technician assignment recorded.";
                return RedirectToAction(nameof(Issue), new { id = model.IssueId });
            }
            catch (TriageValidationException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (TriageConflictException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }

        return await RedisplayIssueAsync(model.IssueId, cancellationToken);
    }

    private async Task<TriageReportViewModel?> BuildReportModelAsync(long reportId, CancellationToken cancellationToken)
    {
        var item = await triage.GetReportAsync(reportId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        var issues = await triage.GetIssuesAsync(cancellationToken);
        return new TriageReportViewModel
        {
            Item = item,
            Issues = issues.Select(issue => new SelectListItem($"{issue.Reference} · {issue.Title} · {issue.PriorityLabel}", issue.Id.ToString())).ToArray(),
            Priorities = triage.GetPriorities().Select(priority => new SelectListItem(
                $"{priority.Label} — {priority.Guidance}", priority.Code)).ToArray(),
            Outcomes = Enum.GetValues<TriageReviewOutcome>()
                .Where(outcome => outcome <= TriageReviewOutcome.NoMaintenanceAction)
                .Select(outcome => new SelectListItem(outcome.ToString(), outcome.ToString())).ToArray()
        };
    }

    private async Task<TriageIssueViewModel?> BuildIssueModelAsync(long issueId, CancellationToken cancellationToken)
    {
        var item = await triage.GetIssueAsync(issueId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        var technicians = await triage.GetTechniciansAsync(cancellationToken);
        return new TriageIssueViewModel
        {
            Item = item,
            Priorities = triage.GetPriorities().Select(priority => new SelectListItem(
                $"{priority.Label} — {priority.Guidance}", priority.Code, priority.Code == item.PriorityCode)).ToArray(),
            Technicians = technicians.Select(technician => new SelectListItem(technician.UserName, technician.Id)).ToArray()
        };
    }

    private async Task<IActionResult> RedisplayReportAsync(long reportId, CancellationToken cancellationToken)
    {
        var model = await BuildReportModelAsync(reportId, cancellationToken);
        return model is null ? NotFound() : View("Details", model);
    }

    private async Task<IActionResult> RedisplayIssueAsync(long issueId, CancellationToken cancellationToken)
    {
        var model = await BuildIssueModelAsync(issueId, cancellationToken);
        return model is null ? NotFound() : View("Issue", model);
    }

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Authenticated reviewer identity is missing.");
}
