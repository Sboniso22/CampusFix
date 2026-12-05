using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace CampusFix.IntegrationTests;

public sealed class FoundationEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.WithWebHostBuilder(builder =>
        builder.UseEnvironment(Environments.Production)).CreateClient();

    [Fact]
    public async Task Health_ReturnsSimpleHealthyResponseWithoutConfigurationDetails()
    {
        using HttpResponseMessage response = await _client.GetAsync("/health");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body);
        Assert.DoesNotContain("ConnectionStrings", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Home_ReturnsResponsiveCampusFixEntryPage()
    {
        using HttpResponseMessage response = await _client.GetAsync("/");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Infrastructure issues deserve a", body);
        Assert.Contains("name=\"viewport\"", body);
        Assert.Contains("subject to validation", body);
    }

    [Fact]
    public async Task Responses_IncludeRequestCorrelationAndSecurityHeaders()
    {
        using HttpResponseMessage response = await _client.GetAsync("/health");

        Assert.True(response.Headers.Contains("X-Request-ID"));
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task SiteStyles_AreServedWithResponsiveBreakpoints()
    {
        using HttpResponseMessage response = await _client.GetAsync("/css/site.css");
        string stylesheet = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("--teal: #087e83", stylesheet);
        Assert.Contains("max-width: 767.98px", stylesheet);
        Assert.Contains("prefers-reduced-motion", stylesheet);
    }
}
