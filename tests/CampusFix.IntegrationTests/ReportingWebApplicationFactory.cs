using CampusFix.Application.Triage;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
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
    private readonly string? sqlServerConnection = Environment.GetEnvironmentVariable("CAMPUSFIX_TEST_SQLSERVER");
    public ReportingWebApplicationFactory()
    {
        if (sqlServerConnection is null) connection.Open();
    }
    public string CampusId { get; private set; } = "1";
    public string LocationId { get; private set; } = "1";
    public string CategoryId { get; private set; } = "1";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureServices(services =>
        {
            // TestServer must not persist shared key-ring files outside the isolated test process.
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.RemoveAll<CampusFixDbContext>();
            services.RemoveAll<DbContextOptions<CampusFixDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<CampusFixDbContext>>();
            if (sqlServerConnection is null)
            {
                services.AddSingleton(connection);
                services.AddDbContext<CampusFixDbContext>((provider, options) => options.UseSqlite(provider.GetRequiredService<SqliteConnection>()));
            }
            else
            {
                services.AddDbContext<CampusFixDbContext>(options => options.UseSqlServer(sqlServerConnection));
            }
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusFixDbContext>();
        if (sqlServerConnection is null)
        {
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            await db.Database.MigrateAsync();
        }
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<CampusFixUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (string role in new[] { TriageRoles.Administrator, TriageRoles.Reviewer, TriageRoles.Technician })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        await EnsureAccountAsync(userManager, TestData.Reporter);
        await EnsureAccountAsync(userManager, TestData.Other);
        var reviewer = await EnsureAccountAsync(userManager, TestData.Reviewer);
        var technician = await EnsureAccountAsync(userManager, TestData.Technician);
        var secondTechnician = await EnsureAccountAsync(userManager, TestData.SecondTechnician);
        if (!await userManager.IsInRoleAsync(reviewer, TriageRoles.Reviewer))
        {
            await userManager.AddToRoleAsync(reviewer, TriageRoles.Reviewer);
        }

        foreach (var eligibleTechnician in new[] { technician, secondTechnician })
        {
            if (!await userManager.IsInRoleAsync(eligibleTechnician, TriageRoles.Technician))
            {
                await userManager.AddToRoleAsync(eligibleTechnician, TriageRoles.Technician);
            }
        }

        var campus = await db.Campuses.SingleOrDefaultAsync(item => item.Code == TestData.CampusCode);
        if (campus is null)
        {
            campus = new Campus(TestData.CampusName, TestData.CampusCode, true);
            db.Campuses.Add(campus);
            await db.SaveChangesAsync();
        }

        var category = await db.FaultCategories.SingleOrDefaultAsync(item => item.Name == TestData.CategoryName);
        if (category is null)
        {
            category = new FaultCategory(TestData.CategoryName, true);
            db.FaultCategories.Add(category);
            await db.SaveChangesAsync();
        }

        var location = await db.Locations.SingleOrDefaultAsync(item => item.CampusId == campus.Id && item.Name == TestData.LocationName);
        if (location is null)
        {
            location = new Location(campus.Id, TestData.LocationName, null, true);
            db.Locations.Add(location);
            await db.SaveChangesAsync();
        }

        CampusId = campus.Id.ToString(); LocationId = location.Id.ToString(); CategoryId = category.Id.ToString();
    }

    private static async Task<CampusFixUser> EnsureAccountAsync(UserManager<CampusFixUser> userManager, string email)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return existing;
        }

        var user = new CampusFixUser { UserName = email, Email = email };
        var result = await userManager.CreateAsync(user, "CampusFixPass123!");
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Unable to provision an ephemeral integration account.");
        }

        return user;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) connection.Dispose();
    }
}
