using CampusFix.Application.Reporting;
using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusFix.Infrastructure.Reporting;

public sealed class ReportService(CampusFixDbContext db, TimeProvider clock) : IReportService
{
    public async Task<IReadOnlyList<CampusOption>> GetCampusesAsync(CancellationToken cancellationToken) =>
        await db.Campuses.AsNoTracking()
            .Where(campus => campus.IsActive)
            .OrderBy(campus => campus.Name)
            .Select(campus => new CampusOption(campus.Id, campus.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LocationOption>> GetLocationsAsync(
        int campusId,
        CancellationToken cancellationToken) =>
        await db.Locations.AsNoTracking()
            .Where(location => location.CampusId == campusId
                && location.IsActive
                && location.Campus.IsActive
                && (location.ParentLocationId == null || location.ParentLocation!.IsActive))
            .OrderBy(location => location.Name)
            .Select(location => new LocationOption(location.Id, location.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CategoryOption>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        await db.FaultCategories.AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .Select(category => new CategoryOption(category.Id, category.Name))
            .ToListAsync(cancellationToken);

    public async Task<string> CreateAsync(CreateReportCommand command, CancellationToken cancellationToken)
    {
        if (!await db.Campuses.AnyAsync(
                campus => campus.Id == command.CampusId && campus.IsActive,
                cancellationToken))
        {
            throw new InvalidReportSelectionException("Select an active campus.");
        }

        if (!await db.Locations.AnyAsync(
                location => location.Id == command.LocationId
                    && location.CampusId == command.CampusId
                    && location.IsActive
                    && location.Campus.IsActive
                    && (location.ParentLocationId == null || location.ParentLocation!.IsActive),
                cancellationToken))
        {
            throw new InvalidReportSelectionException("Select an active location within the selected campus.");
        }

        if (!await db.FaultCategories.AnyAsync(
                category => category.Id == command.FaultCategoryId && category.IsActive,
                cancellationToken))
        {
            throw new InvalidReportSelectionException("Select an active fault category.");
        }

        string description = command.Description.Trim();
        if (description.Length is < 10 or > 4000)
        {
            throw new InvalidReportSelectionException("Description must contain between 10 and 4000 characters.");
        }

        DateTimeOffset submittedAtUtc = clock.GetUtcNow().ToUniversalTime();
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var report = new FaultReport(
                ReportReferenceGenerator.Generate(submittedAtUtc),
                command.ReporterId,
                command.CampusId,
                command.LocationId,
                command.FaultCategoryId,
                description,
                submittedAtUtc);
            report.AddInitialStatus(submittedAtUtc);
            db.FaultReports.Add(report);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return report.Reference;
            }
            catch (DbUpdateException) when (attempt < 2)
            {
                db.ChangeTracker.Clear();
            }
        }

        throw new InvalidOperationException("A unique report reference could not be allocated.");
    }

    public async Task<IReadOnlyList<ReportListItem>> GetMineAsync(
        string reporterId,
        CancellationToken cancellationToken)
    {
        var reports = await db.FaultReports.AsNoTracking()
            .Where(report => report.ReporterId == reporterId)
            .Include(report => report.Location)
            .Include(report => report.FaultCategory)
            .Include(report => report.StatusHistory)
            .ToListAsync(cancellationToken);

        return reports
            .OrderByDescending(report => report.SubmittedAtUtc)
            .Select(report => new ReportListItem(
                report.Id,
                report.Reference,
                report.FaultCategory.Name,
                report.Location.Name,
                report.SubmittedAtUtc,
                GetCurrentStatus(report)))
            .ToList();
    }

    public async Task<ReportDetails?> GetMineByIdAsync(
        long id,
        string reporterId,
        CancellationToken cancellationToken)
    {
        FaultReport? report = await LoadMine(db.FaultReports.AsNoTracking()
                .Where(report => report.Id == id && report.ReporterId == reporterId))
            .SingleOrDefaultAsync(cancellationToken);
        return ToDetails(report);
    }

    public async Task<ReportDetails?> GetMineByReferenceAsync(
        string reference,
        string reporterId,
        CancellationToken cancellationToken)
    {
        FaultReport? report = await LoadMine(db.FaultReports.AsNoTracking()
                .Where(report => report.Reference == reference && report.ReporterId == reporterId))
            .SingleOrDefaultAsync(cancellationToken);
        return ToDetails(report);
    }

    private static IQueryable<FaultReport> LoadMine(IQueryable<FaultReport> query) =>
        query.Include(report => report.Campus)
            .Include(report => report.Location)
            .Include(report => report.FaultCategory)
            .Include(report => report.StatusHistory);

    private static string GetCurrentStatus(FaultReport report) =>
        report.StatusHistory
            .OrderByDescending(item => item.ChangedAtUtc)
            .ThenByDescending(item => item.Id)
            .Select(item => item.Status.ToString())
            .FirstOrDefault() ?? "Unknown";

    private static ReportDetails? ToDetails(FaultReport? report) => report is null
        ? null
        : new ReportDetails(
            report.Id,
            report.Reference,
            report.Description,
            report.CampusId,
            report.Campus.Name,
            report.LocationId,
            report.Location.Name,
            report.FaultCategoryId,
            report.FaultCategory.Name,
            report.SubmittedAtUtc,
            GetCurrentStatus(report),
            report.StatusHistory
                .OrderBy(item => item.ChangedAtUtc)
                .ThenBy(item => item.Id)
                .Select(item => new ReportStatusItem(
                    item.Status.ToString(),
                    item.ChangedAtUtc,
                    item.ChangedByUserId,
                    item.Note))
                .ToList());
}

public sealed class InvalidReportSelectionException(string message) : Exception(message);

public static class DevelopmentSeed
{
    public static async Task ApplyAsync(IServiceProvider root, CancellationToken cancellationToken = default)
    {
        using var scope = root.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        var campus = await db.Campuses.SingleOrDefaultAsync(
            item => item.Code == "DEV-CAMPUS",
            cancellationToken);
        if (campus is null)
        {
            campus = new Campus("Development Campus (synthetic)", "DEV-CAMPUS", true);
            db.Campuses.Add(campus);
            await db.SaveChangesAsync(cancellationToken);
        }

        foreach (string name in new[]
                 {
                     "Development Building A (synthetic)",
                     "Development Building B (synthetic)"
                 })
        {
            if (!await db.Locations.AnyAsync(
                    location => location.CampusId == campus.Id && location.Name == name,
                    cancellationToken))
            {
                db.Locations.Add(new Location(campus.Id, name, null, true));
            }
        }

        foreach (string name in new[]
                 {
                     "Electrical (development)",
                     "Plumbing (development)",
                     "Building fabric (development)",
                     "Cleaning (development)"
                 })
        {
            if (!await db.FaultCategories.AnyAsync(category => category.Name == name, cancellationToken))
            {
                db.FaultCategories.Add(new FaultCategory(name, true));
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (string roleName in new[] { TriageRoles.Administrator, TriageRoles.Reviewer, TriageRoles.Technician })
        {
            if (!await roles.RoleExistsAsync(roleName))
            {
                await roles.CreateAsync(new IdentityRole(roleName));
            }
        }
    }
}
