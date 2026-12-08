using System.Security.Claims;
using CampusFix.Application.Reporting;
using CampusFix.Infrastructure.Reporting;
using CampusFix.Web.Models.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusFix.Web.Controllers;

[Authorize]
public sealed class ReportsController(IReportService reports) : Controller
{
    [HttpGet] public async Task<IActionResult> Create(CancellationToken ct) => View(await PopulateAsync(new ReportInputModel(), ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReportInputModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(await PopulateAsync(model, ct));
        try
        {
            string reference = await reports.CreateAsync(new CreateReportCommand(User.FindFirstValue(ClaimTypes.NameIdentifier)!, model.CampusId, model.LocationId, model.FaultCategoryId, model.Description), ct);
            return RedirectToAction(nameof(Confirmation), new { reference });
        }
        catch (InvalidReportSelectionException e) { ModelState.AddModelError(string.Empty, e.Message); return View(await PopulateAsync(model, ct)); }
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(string reference, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reference)) return NotFound();
        var report = await reports.GetMineByReferenceAsync(reference, User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct);
        return report is null ? NotFound() : View(report);
    }
    [HttpGet] public async Task<IActionResult> Mine(CancellationToken ct) => View(await reports.GetMineAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct));
    [HttpGet]
    public async Task<IActionResult> Details(long id, CancellationToken ct)
    {
        if (id <= 0) return NotFound();
        var report = await reports.GetMineByIdAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct);
        return report is null ? NotFound() : View(report);
    }

    [HttpGet]
    public async Task<IActionResult> Locations(int campusId, CancellationToken ct)
    {
        if (campusId <= 0) return BadRequest();
        return Json(await reports.GetLocationsAsync(campusId, ct));
    }

    private async Task<ReportInputModel> PopulateAsync(ReportInputModel model, CancellationToken ct)
    {
        model.Campuses = (await reports.GetCampusesAsync(ct)).Select(x => new SelectListItem(x.Name, x.Id.ToString())).ToList();
        if (model.CampusId > 0)
        {
            model.Locations = (await reports.GetLocationsAsync(model.CampusId, ct)).Select(x => new SelectListItem(x.Name, x.Id.ToString())).ToList();
        }
        else
        {
            var locations = new List<SelectListItem>();
            foreach (var campus in model.Campuses)
            {
                var campusLocations = await reports.GetLocationsAsync(int.Parse(campus.Value!), ct);
                locations.AddRange(campusLocations.Select(x => new SelectListItem($"{campus.Text} — {x.Name}", x.Id.ToString())));
            }
            model.Locations = locations;
        }
        model.Categories = (await reports.GetCategoriesAsync(ct)).Select(x => new SelectListItem(x.Name, x.Id.ToString())).ToList();
        return model;
    }
}
