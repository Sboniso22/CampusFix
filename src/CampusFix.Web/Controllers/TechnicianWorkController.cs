using System.Security.Claims;
using CampusFix.Application.Triage;
using CampusFix.Web.Models.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusFix.Web.Controllers;

[Authorize(Roles = TriageRoles.Technician)]
public sealed class TechnicianWorkController(ITechnicianOperationsService work) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(new TechnicianQueueViewModel { Items = await work.GetAssignedWorkAsync(CurrentUserId(), cancellationToken) });

    [HttpGet]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        var item = await work.GetAssignedIssueAsync(id, CurrentUserId(), cancellationToken);
        return item is null ? NotFound() : View(new TechnicianDetailsViewModel { Item = item });
    }

    [HttpPost]
    public Task<IActionResult> Start(long issueId, CancellationToken cancellationToken) =>
        PerformAsync(issueId, () => work.StartAsync(new WorkActivityCommand(issueId, "Work started.", CurrentUserId()), cancellationToken), cancellationToken);

    [HttpPost]
    public Task<IActionResult> Progress(WorkActionInputModel model, CancellationToken cancellationToken) =>
        PerformAsync(model.IssueId, () => work.RecordProgressAsync(new WorkActivityCommand(model.IssueId, model.Details, CurrentUserId()), cancellationToken), cancellationToken, model);

    [HttpPost]
    public Task<IActionResult> Block(WorkActionInputModel model, CancellationToken cancellationToken) =>
        PerformAsync(model.IssueId, () => work.BlockAsync(new WorkActivityCommand(model.IssueId, model.Details, CurrentUserId()), cancellationToken), cancellationToken, model);

    [HttpPost]
    public Task<IActionResult> Resume(WorkActionInputModel model, CancellationToken cancellationToken) =>
        PerformAsync(model.IssueId, () => work.ResumeAsync(new WorkActivityCommand(model.IssueId, model.Details, CurrentUserId()), cancellationToken), cancellationToken, model);

    [HttpPost]
    public Task<IActionResult> SubmitCompletion(CompletionInputModel model, CancellationToken cancellationToken) =>
        PerformAsync(model.IssueId, () => work.SubmitCompletionAsync(new CompleteWorkCommand(
            model.IssueId, model.WorkPerformed, model.Description, model.Notes ?? "", CurrentUserId()), cancellationToken), cancellationToken, completion: model);

    private async Task<IActionResult> PerformAsync(
        long issueId,
        Func<Task> action,
        CancellationToken cancellationToken,
        WorkActionInputModel? actionModel = null,
        CompletionInputModel? completion = null)
    {
        if (actionModel is not null && !TryValidateModel(actionModel)) return await RedisplayAsync(issueId, cancellationToken);
        if (completion is not null && !TryValidateModel(completion)) return await RedisplayAsync(issueId, cancellationToken);

        try
        {
            await action();
            TempData["WorkMessage"] = "Work activity recorded.";
            return RedirectToAction(nameof(Details), new { id = issueId });
        }
        catch (WorkWorkflowException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
        }
        catch (WorkConflictException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
        }

        return await RedisplayAsync(issueId, cancellationToken);
    }

    private async Task<IActionResult> RedisplayAsync(long issueId, CancellationToken cancellationToken)
    {
        var item = await work.GetAssignedIssueAsync(issueId, CurrentUserId(), cancellationToken);
        return item is null ? NotFound() : View("Details", new TechnicianDetailsViewModel { Item = item });
    }

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Authenticated technician identity is missing.");
}
