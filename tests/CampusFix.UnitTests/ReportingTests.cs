using CampusFix.Application.Reporting;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using CampusFix.Infrastructure.Reporting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusFix.UnitTests;

public sealed class ReportingTests
{
    [Fact]
    public void ReferenceGenerator_ReturnsHumanReadableValuesAndAvoidsAmbiguousCharacters()
    {
        var instant = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
        var references = Enumerable.Range(0, 200).Select(_ => ReportReferenceGenerator.Generate(instant)).ToArray();
        Assert.All(references, value => Assert.Matches("^CF-2026-[2-9A-HJKMNP-TV-Z]{10}$", value));
        Assert.Equal(references.Length, references.Distinct().Count());
    }

    [Fact]
    public void NewReport_CanOnlyAddSubmittedStatusHistory()
    {
        var now = DateTimeOffset.UtcNow;
        var report = new FaultReport("CF-2026-ABCDEFG234", "owner", 1, 1, 1, "Leaking pipe near entrance", now);
        report.AddInitialStatus(now);
        var item = Assert.Single(report.StatusHistory);
        Assert.Equal(ReportStatus.Submitted, item.Status);
        Assert.Equal("owner", item.ChangedByUserId);
        Assert.Equal(now, item.ChangedAtUtc);
    }

    [Fact]
    public async Task ReportService_PersistsUniqueReferenceAndHistoryAndScopesReadsToOwner()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<CampusFixDbContext>().UseSqlite(connection).Options;
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));
        await using var db = new CampusFixDbContext(options, clock);
        await db.Database.EnsureCreatedAsync();
        db.Users.Add(new CampusFixUser { Id = "owner-a", UserName = "owner-a@example.test", Email = "owner-a@example.test" });
        db.Users.Add(new CampusFixUser { Id = "owner-b", UserName = "owner-b@example.test", Email = "owner-b@example.test" });
        var campus = new Campus("Synthetic campus", "SYNTH", true);
        var category = new FaultCategory("Electrical", true);
        db.Campuses.Add(campus);
        db.FaultCategories.Add(category);
        await db.SaveChangesAsync();
        var location = new Location(campus.Id, "Synthetic building", null, true);
        db.Locations.Add(location);
        await db.SaveChangesAsync();

        var service = new ReportService(db, clock);
        string reference = await service.CreateAsync(new CreateReportCommand("owner-a", campus.Id, location.Id, category.Id, "Light fitting is not working"), default);
        var report = Assert.Single(await db.FaultReports.Include(x => x.StatusHistory).ToListAsync());
        Assert.Equal(reference, report.Reference);
        Assert.Equal(clock.GetUtcNow(), report.SubmittedAtUtc);
        Assert.Equal("owner-a", report.ReporterId);
        var initialStatus = Assert.Single(report.StatusHistory);
        Assert.Equal(ReportStatus.Submitted, initialStatus.Status);
        Assert.Equal("owner-a", initialStatus.ChangedByUserId);
        Assert.Equal(clock.GetUtcNow(), initialStatus.ChangedAtUtc);
        db.FaultReports.Add(new FaultReport(reference, "owner-a", campus.Id, location.Id, category.Id, "Duplicate reference should fail", clock.GetUtcNow()));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        Assert.NotNull(await service.GetMineByReferenceAsync(reference, "owner-a", default));
        Assert.Null(await service.GetMineByReferenceAsync(reference, "owner-b", default));
        Assert.Empty(await service.GetMineAsync("owner-b", default));
    }

    [Fact]
    public async Task ReportService_RejectsInactiveAndMismatchedCatalogValues()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<CampusFixDbContext>().UseSqlite(connection).Options;
        await using var db = new CampusFixDbContext(options, new FixedTimeProvider(DateTimeOffset.UtcNow));
        await db.Database.EnsureCreatedAsync();
        db.Users.Add(new CampusFixUser { Id = "owner", UserName = "owner@example.test", Email = "owner@example.test" });
        var campus = new Campus("Campus", "C1"); db.Campuses.Add(campus); var category = new FaultCategory("Electrical"); db.FaultCategories.Add(category); await db.SaveChangesAsync();
        var location = new Location(campus.Id, "Room 1"); db.Locations.Add(location); await db.SaveChangesAsync();
        var service = new ReportService(db, new FixedTimeProvider(DateTimeOffset.UtcNow));
        location.Deactivate();
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidReportSelectionException>(() => service.CreateAsync(new("owner", campus.Id, location.Id, category.Id, "A sufficiently detailed problem"), default));
        Assert.Empty(await service.GetLocationsAsync(campus.Id, default));
        var activeLocation = new Location(campus.Id, "Room 2");
        var inactiveCategory = new FaultCategory("Plumbing");
        db.Locations.Add(activeLocation);
        db.FaultCategories.Add(inactiveCategory);
        await db.SaveChangesAsync();
        inactiveCategory.Deactivate();
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidReportSelectionException>(() => service.CreateAsync(new("owner", campus.Id, activeLocation.Id, inactiveCategory.Id, "A sufficiently detailed problem"), default));
        await Assert.ThrowsAsync<InvalidReportSelectionException>(() => service.CreateAsync(new("owner", campus.Id, activeLocation.Id, category.Id, "short"), default));
        Assert.Empty(await db.FaultReports.ToListAsync());
    }

    private sealed class FixedTimeProvider(DateTimeOffset instant) : TimeProvider { public override DateTimeOffset GetUtcNow() => instant; }
}
