using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CampusFix.IntegrationTests;

public sealed class FoundationEndpointsTests(FoundationWebApplicationFactory factory)
    : IClassFixture<FoundationWebApplicationFactory>
{
    private readonly HttpClient _client = factory.WithWebHostBuilder(builder =>
        builder.UseEnvironment(Environments.Production)).CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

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

    [Fact]
    public async Task ReportingPages_RequireAuthentication()
    {
        using HttpResponseMessage response = await _client.GetAsync("/Reports/Create");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.EndsWith("/Account/Login", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("Sign in", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task LoginPost_WithoutAntiforgeryToken_IsRejected()
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "nobody@example.test",
            ["Password"] = "IncorrectPassword123"
        });

        using HttpResponseMessage response = await _client.PostAsync("/Account/Login", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

public sealed class FoundationWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
            services.AddDataProtection().UseEphemeralDataProtectionProvider());
    }
}
