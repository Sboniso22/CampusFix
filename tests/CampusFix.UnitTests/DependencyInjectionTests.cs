using CampusFix.Application;
using CampusFix.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusFix.UnitTests;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_RegistersSystemTimeProviderAsSingleton()
    {
        var services = new ServiceCollection();

        services.AddApplication();

        using ServiceProvider provider = services.BuildServiceProvider();
        TimeProvider first = provider.GetRequiredService<TimeProvider>();
        TimeProvider second = provider.GetRequiredService<TimeProvider>();

        Assert.Same(TimeProvider.System, first);
        Assert.Same(first, second);
    }

    [Fact]
    public void AddInfrastructure_RequiresDefaultConnectionConfiguration()
    {
        var services = new ServiceCollection();
        IConfiguration configuration = new ConfigurationBuilder().Build();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => services.AddInfrastructure(configuration));

        Assert.Contains("DefaultConnection", exception.Message);
    }
}
