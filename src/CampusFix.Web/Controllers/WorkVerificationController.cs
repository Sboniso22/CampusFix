using System.Security.Claims;
using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Web.Models.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusFix.Web.Controllers;

[Authorize(Policy = TriageRoles.ReviewerPolicy)]
public sealed class WorkVerificationController(ITechnicianOperationsService work) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(new VerificationQueueViewModel { Items = await work.GetVerificationQueueAsync(cancellationToken) });

    [HttpGet]
    public async Task<IActionResult> Blocked(CancellationToken cancellationToken) =>
        View(new TechnicianQueueViewModel { Items = await work.GetBlockedWorkAsync(cancellationToken) });

    [HttpGet]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        var item = await work.GetVerificationDetailsAsync(id, cancellationToken);
        return item is null ? NotFound() : View(new WorkVerificationViewModel
        {
            Item = item,
            Decision = new VerificationInputModel
            {
                IssueId = item.IssueId,
                CompletionId = item.Completions.OrderByDescending(completion => completion.SubmittedAtUtc).FirstOrDefault()?.Id ?? 0
            }
        });
    }

    [HttpPost]
    public async Task<IActionResult> Decide([Bind(Prefix = "Decision")] VerificationInputModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid && Enum.TryParse(model.Outcome, true, out CompletionVerificationOutcome outcome)
            && Enum.IsDefined(outcome))
        {
            try
            {
                await work.VerifyAsync(new VerifyWorkCommand(model.IssueId, model.CompletionId, outcome,
                    model.Comments ?? "", CurrentUserId()), cancellationToken);
                TempData["WorkMessage"] = outcome == CompletionVerificationOutcome.Approved
                    ? "Completion approved and work marked complete."
                    : "Work returned to the technician with your comments.";
                return RedirectToAction(nameof(Index));
            }
            catch (WorkWorkflowException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
            catch (WorkConflictException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }
        else
        {
            ModelState.AddModelError(nameof(model.Outcome), "Choose a valid verification outcome.");
        }

        var item = await work.GetVerificationDetailsAsync(model.IssueId, cancellationToken);
        return item is null ? NotFound() : View("Details", new WorkVerificationViewModel { Item = item, Decision = model });
    }

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Authenticated verifier identity is missing.");
}
