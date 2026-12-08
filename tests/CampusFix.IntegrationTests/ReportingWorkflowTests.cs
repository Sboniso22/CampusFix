using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CampusFix.IntegrationTests;

public sealed class ReportingWorkflowTests(ReportingWebApplicationFactory factory) : IClassFixture<ReportingWebApplicationFactory>
{
    [Fact]
    public async Task AuthenticatedReporter_CreatesViewsAndOwnsPrivateReport()
    {
        using var reporter = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        await factory.InitializeDatabaseAsync();
        await SignInAsync(reporter, "reporter@example.test");
        using var formResponse = await reporter.GetAsync("/Reports/Create");
        Assert.Equal(HttpStatusCode.OK, formResponse.StatusCode);
        var fields = await ReadFormAsync(formResponse);
        fields["CampusId"] = factory.CampusId;
        fields["LocationId"] = factory.LocationId;
        fields["FaultCategoryId"] = factory.CategoryId;
        fields["Description"] = "Ceiling light flickers in the synthetic test building.";
        using var submission = await reporter.PostAsync("/Reports/Create", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, submission.StatusCode);
        string confirmationPath = submission.Headers.Location!.ToString();
        Assert.StartsWith("/Reports/Confirmation?reference=CF-2026-", confirmationPath);
        using var confirmation = await reporter.GetAsync(confirmationPath);
        string confirmationHtml = await confirmation.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, confirmation.StatusCode);
        Assert.Contains("Report received", confirmationHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Submitted", confirmationHtml);

        using var mine = await reporter.GetAsync("/Reports/Mine");
        string mineHtml = await mine.Content.ReadAsStringAsync();
        string reference = Regex.Match(confirmationHtml, "CF-2026-[A-Z2-9]+").Value;
        Assert.False(string.IsNullOrEmpty(reference));
        Assert.Contains(reference, mineHtml);
        Assert.Contains("Synthetic test building", mineHtml);

        using var other = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        await SignInAsync(other, "other@example.test");
        string reportId = Regex.Match(confirmationHtml, @"/Reports/Details/(\d+)").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(reportId));
        using var details = await reporter.GetAsync($"/Reports/Details/{reportId}");
        string detailsHtml = await details.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        Assert.Contains("Ceiling light flickers in the synthetic test building.", detailsHtml);
        Assert.Contains("Status history", detailsHtml);
        Assert.Contains("Submitted", detailsHtml);
        using var privateResponse = await other.GetAsync($"/Reports/Details/{reportId}");
        Assert.Equal(HttpStatusCode.NotFound, privateResponse.StatusCode);
    }

    internal static async Task SignInAsync(HttpClient client, string email)
    {
        using var loginPage = await client.GetAsync("/Account/Login");
        string html = await loginPage.Content.ReadAsStringAsync();
        var fields = new Dictionary<string, string> { ["Email"] = email, ["Password"] = "CampusFixPass123!" };
        fields["__RequestVerificationToken"] = Token(html);
        using var result = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
    }

    internal static async Task<Dictionary<string, string>> ReadFormAsync(HttpResponseMessage response)
    {
        string html = await response.Content.ReadAsStringAsync();
        return new Dictionary<string, string> { ["__RequestVerificationToken"] = Token(html) };
    }

    private static string Token(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, "Antiforgery token field was missing from the form.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
}

public sealed class ReportValidationTests(ReportingWebApplicationFactory factory) : IClassFixture<ReportingWebApplicationFactory>
{
    [Fact]
    public async Task MissingRequiredFields_AreRejectedByTheServer()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        await factory.InitializeDatabaseAsync();
        await ReportingWorkflowTests.SignInAsync(client, "reporter@example.test");
        using var page = await client.GetAsync("/Reports/Create");
        var fields = await ReportingWorkflowTests.ReadFormAsync(page);
        fields["Description"] = "";

        using var response = await client.PostAsync("/Reports/Create", new FormUrlEncodedContent(fields));
        string html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Choose a campus", html);
        Assert.Contains("Choose a location", html);
        Assert.Contains("Choose a fault category", html);
        Assert.Contains("Describe the issue", html);
        using var mine = await client.GetAsync("/Reports/Mine");
        Assert.Contains("No reports yet", await mine.Content.ReadAsStringAsync());
    }
}
