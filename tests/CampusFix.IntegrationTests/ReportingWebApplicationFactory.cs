using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CampusFix.IntegrationTests;

public sealed class ReportingWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    public ReportingWebApplicationFactory() => connection.Open();
    public string CampusId { get; private set; } = "1";
    public string LocationId { get; private set; } = "1";
    public string CategoryId { get; private set; } = "1";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<CampusFixDbContext>();
            services.RemoveAll<DbContextOptions<CampusFixDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<CampusFixDbContext>>();
            services.AddSingleton(connection);
            services.AddDbContext<CampusFixDbContext>((provider, options) => options.UseSqlite(provider.GetRequiredService<SqliteConnection>()));
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        await db.Database.EnsureCreatedAsync();
        if (await db.Users.AnyAsync()) return;
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<CampusFixUser>>();
        await userManager.CreateAsync(new CampusFixUser { UserName = "reporter@example.test", Email = "reporter@example.test" }, "CampusFixPass123!");
        await userManager.CreateAsync(new CampusFixUser { UserName = "other@example.test", Email = "other@example.test" }, "CampusFixPass123!");
        var campus = new Campus("Synthetic integration campus", "TEST-CAMPUS", true);
        var category = new FaultCategory("Electrical (test)", true);
        db.Campuses.Add(campus);
        db.FaultCategories.Add(category);
        await db.SaveChangesAsync();
        var location = new Location(campus.Id, "Synthetic test building", null, true);
        db.Locations.Add(location);
        await db.SaveChangesAsync();
        CampusId = campus.Id.ToString(); LocationId = location.Id.ToString(); CategoryId = category.Id.ToString();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) connection.Dispose();
    }
}
