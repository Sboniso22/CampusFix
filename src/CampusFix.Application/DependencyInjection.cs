using Microsoft.Extensions.DependencyInjection;

namespace CampusFix.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        return services;
    }
}
