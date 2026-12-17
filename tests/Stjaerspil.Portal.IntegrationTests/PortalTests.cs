using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

public class PortalTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Front_page_shows_portal_name_in_danish()
    {
        var response = await factory.CreateClient().GetAsync("/", Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<html lang=\"da\">", html);
        Assert.Contains("Stjær Spillet</h1>", html);
        Assert.Contains("<title>Stjær Spillet · Gratis spil for børn i Stjær</title>", html);
    }

    [Theory]
    [InlineData("/favicon.ico", "image/x-icon")]
    [InlineData("/favicon.svg", "image/svg+xml")]
    [InlineData("/apple-touch-icon.png", "image/png")]
    [InlineData("/icon-192.png", "image/png")]
    [InlineData("/icon-512.png", "image/png")]
    [InlineData("/icon-maskable-512.png", "image/png")]
    [InlineData("/site.webmanifest", "application/manifest+json")]
    public async Task Icons_and_manifest_are_served(string path, string contentType)
    {
        var response = await factory.CreateClient().GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Layout_links_favicons_and_manifest()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("rel=\"apple-touch-icon\"", html);
        Assert.Contains("rel=\"manifest\"", html);
        Assert.Matches("rel=\"icon\" href=\"/favicon[^\"]*\\.ico\"", html);
    }

    [Fact]
    public async Task Front_page_sends_security_headers()
    {
        var response = await factory.CreateClient().GetAsync("/", Ct);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Health_checks_database()
    {
        var response = await factory.CreateClient().GetAsync("/health", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Liveness_is_healthy()
    {
        var response = await factory.CreateClient().GetAsync("/health/live", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Migrations_are_applied_on_startup()
    {
        _ = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync(Ct));
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync(Ct));
    }

    [Fact]
    public async Task Www_redirects_permanently_to_canonical_host()
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/privatliv?x=1");
        request.Headers.Host = "www.stjaerspillet.dk";

        var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("https://stjaerspillet.dk/privatliv?x=1", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("stjaerspil.dk")]
    [InlineData("www.stjaerspil.dk")]
    public async Task Short_domain_redirects_to_canonical_host(string host)
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = host;

        var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("https://stjaerspillet.dk/", response.Headers.Location?.ToString());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Game_subdomain_is_not_redirected()
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = "borg.stjaerspillet.dk";

        var response = await client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_page_returns_danish_404()
    {
        var response = await factory.CreateClient().GetAsync("/findes-ikke", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Siden findes ikke.", await response.Content.ReadAsStringAsync(Ct));
    }
}
