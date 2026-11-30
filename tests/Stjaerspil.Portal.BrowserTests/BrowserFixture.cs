using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Stjaerspil.Portal.Infrastructure.Sms;
using Testcontainers.PostgreSql;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Kører portalen på en rigtig Kestrel-port med falsk SMS og PostgreSQL, og en headless Chromium.</summary>
public sealed class BrowserFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:18-alpine").Build();
    private PortalApp? _app;

    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;
    public string BaseUrl { get; private set; } = "";
    public FakeSmsGateway Sms => _app!.Services.GetRequiredService<FakeSmsGateway>();

    public async ValueTask InitializeAsync()
    {
        await _db.StartAsync();
        _app = new PortalApp(_db.GetConnectionString());
        _app.UseKestrel(0);
        _app.StartServer();
        BaseUrl = _app.ClientOptions.BaseAddress.ToString().TrimEnd('/');

        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        var executable = Environment.GetEnvironmentVariable("PLAYWRIGHT_CHROMIUM_EXECUTABLE");
        Browser = await Playwright.Chromium.LaunchAsync(new()
        {
            Headless = true,
            ExecutablePath = string.IsNullOrEmpty(executable) ? null : executable,
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null) await Browser.DisposeAsync();
        Playwright?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
        await _db.DisposeAsync();
    }

    private sealed class PortalApp(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Portal", connectionString);
            builder.UseSetting("Sms:Provider", "Fake");
            builder.UseSetting("Login:SmsOnlyToAdmins", "false");
            builder.UseSetting("Portal:CookieDomain", "");
            builder.UseSetting("Portal:CanonicalHost", "");
        }
    }
}
