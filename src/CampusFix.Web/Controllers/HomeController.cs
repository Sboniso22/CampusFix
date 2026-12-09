using System.Diagnostics;
using System.Security.Claims;
using CampusFix.Application.Notifications;
using CampusFix.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusFix.Web.Controllers;

public class HomeController(IWorkspaceService workspace) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true) return View();
        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var dashboard = await workspace.GetDashboardAsync(userId,
            User.IsInRole("TriageReviewer") || User.IsInRole("Administrator"),
            User.IsInRole("Technician"), cancellationToken);
        ViewBag.UnreadCount = await workspace.GetUnreadCountAsync(userId, cancellationToken);
        return View("Dashboard", dashboard);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Notifications(CancellationToken cancellationToken)
    {
        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var items = await workspace.GetNotificationsAsync(userId, cancellationToken);
        ViewBag.UnreadCount = items.Count(item => !item.IsRead);
        return View("Notifications", items);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> MarkNotificationRead(long id, CancellationToken cancellationToken)
    {
        if (!await workspace.MarkReadAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken)) return NotFound();
        return RedirectToAction(nameof(Notifications));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
