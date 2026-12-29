using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Npgsql;
using Stjaerspil.Portal.Infrastructure.Sms;
using Testcontainers.PostgreSql;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Kører portalen på en rigtig Kestrel-port med falsk SMS og PostgreSQL, og en headless Chromium.</summary>
public class BrowserFixture : IAsyncLifetime
{
    // Én container til alle testklasserne, og den er startet, før den første browser åbner. Starter eller stopper Docker en container imens,
    // skifter maskinens netværk, og Chromium afbryder sidens scripts med ERR_NETWORK_CHANGED. Testcontainers fjerner den, når testene er slut.
    private static readonly Lazy<Task<PostgreSqlContainer>> Postgres = new(async () =>
    {
        var container = new PostgreSqlBuilder("postgres:18-alpine").Build();
        await container.StartAsync();
        return container;
    });

    /// <summary>Hver testklasse har sin egen database. Portalen opretter den selv ved start.</summary>
    private readonly string _database = $"portal_{Guid.NewGuid():N}";
    private string _connectionString = "";
    private PortalApp? _app;
    private IBrowser? _webKit;

    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;
    public string BaseUrl { get; private set; } = "";
    public int Port { get; private set; }

    /// <summary>Ekstra indstillinger for portalen i en afledt fixture.</summary>
    protected virtual void ConfigurePortal(IWebHostBuilder builder) { }

    protected virtual string[] BrowserArgs => [];

    /// <summary>Venter, til bykortet er tegnet. På en langsom maskine tager det mere end de 5 sekunder, Playwright ellers giver.</summary>
    public static Task MapReadyAsync(IPage page) =>
        Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-kort", "klar", new() { Timeout = 15_000 });

    public FakeSmsGateway Sms => _app!.Services.GetRequiredService<FakeSmsGateway>();

    public async ValueTask InitializeAsync()
    {
        _connectionString = new NpgsqlConnectionStringBuilder((await Postgres.Value).GetConnectionString()) { Database = _database }.ConnectionString;
        _app = new PortalApp(_connectionString, ConfigurePortal);
        _app.UseKestrel(0);
        _app.StartServer();
        BaseUrl = _app.ClientOptions.BaseAddress.ToString().TrimEnd('/');

        // Varm appen op (JIT, EF-model, første databasekald), så første browser-assertion ikke rammer koldstart på CI.
        using (var http = new HttpClient { BaseAddress = new Uri(BaseUrl), Timeout = TimeSpan.FromSeconds(60) })
        {
            (await http.GetAsync("/health")).EnsureSuccessStatusCode();
            (await http.GetAsync("/api/v1/mig")).EnsureSuccessStatusCode();
            (await http.GetAsync("/log-ind")).EnsureSuccessStatusCode();
        }

        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        var executable = Environment.GetEnvironmentVariable("PLAYWRIGHT_CHROMIUM_EXECUTABLE");
        Browser = await Playwright.Chromium.LaunchAsync(new()
        {
            Headless = true,
            ExecutablePath = string.IsNullOrEmpty(executable) ? null : executable,
            Args = BrowserArgs,
        });
        Port = new Uri(BaseUrl).Port;
    }

    /// <summary>Samme motor som i alle browsere på iPhone og iPad. Startes kun af de tests, der bruger den.</summary>
    public async Task<IBrowser> WebKitAsync() => _webKit ??= await Playwright.Webkit.LaunchAsync();

    /// <summary>Som en udgivelse: en ny portal på den samme adresse og database.</summary>
    public async Task RestartPortalAsync()
    {
        await _app!.DisposeAsync();
        _app = new PortalApp(_connectionString, ConfigurePortal);
        _app.UseKestrel(Port);
        _app.StartServer();
    }

    public async ValueTask DisposeAsync()
    {
        if (_webKit is not null) await _webKit.DisposeAsync();
        if (Browser is not null) await Browser.DisposeAsync();
        Playwright?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
    }

    private sealed class PortalApp(string connectionString, Action<IWebHostBuilder> configure) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Portal", connectionString);
            builder.UseSetting("Sms:Provider", "Fake");
            builder.UseSetting("Portal:CookieDomain", "");
            builder.UseSetting("Portal:CanonicalHost", "");
            configure(builder);
        }
    }
}
