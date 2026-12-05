using CampusFix.Infrastructure.Persistence;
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
        string connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<CampusFixDbContext>(options => options.UseSqlServer(
            connectionString,
            sqlServer => sqlServer
                .MigrationsAssembly(typeof(CampusFixDbContext).Assembly.FullName!)
                .EnableRetryOnFailure(maxRetryCount: 3)));

        return services;
    }
}
