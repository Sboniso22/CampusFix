using CampusFix.Application.Notifications;
using CampusFix.Application.Reporting;
using CampusFix.Application.Triage;
using CampusFix.Infrastructure.Identity;
using CampusFix.Infrastructure.Persistence;
using CampusFix.Infrastructure.Reporting;
using CampusFix.Infrastructure.Triage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusFix.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? configuredConnectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured.");
        }

        string connectionString = configuredConnectionString;

        services.AddDbContext<CampusFixDbContext>(options => options.UseSqlServer(
            connectionString,
            sqlServer => sqlServer
                .MigrationsAssembly(typeof(CampusFixDbContext).Assembly.FullName!)
                .EnableRetryOnFailure(maxRetryCount: 3)));
        services.AddIdentity<CampusFixUser, IdentityRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<CampusFixDbContext>().AddDefaultTokenProviders();
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = true;
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
        });
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<ITriageService, TriageService>();
        services.AddScoped<ITechnicianOperationsService, TechnicianOperationsService>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<NotificationWriter>();

        return services;
    }
}
