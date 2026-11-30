using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Stjaerspil.Portal.Infrastructure.Sms;
using Testcontainers.PostgreSql;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Starter portalen mod en rigtig PostgreSQL i en container (samme major som i Coolify) og falsk SMS.</summary>
public sealed class PortalFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminPhone = "+4529999999";

    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public FakeSmsGateway Sms => Services.GetRequiredService<FakeSmsGateway>();

    public async ValueTask InitializeAsync() => await _db.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Portal", _db.GetConnectionString());
        builder.UseSetting("Sms:Provider", "Fake");
        builder.UseSetting("Login:SmsOnlyToAdmins", "false");
        builder.UseSetting("Login:AdminPhones:0", AdminPhone);
        builder.UseSetting("Login:MaxRequestsPerIpPer10Minutes", "100000");
        builder.UseSetting("Login:MaxSmsPerDay", "100000");
        builder.ConfigureServices(s => s.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));
    }

    /// <summary>Klient over https (cookies er Secure) med egen cookie-krukke.</summary>
    public HttpClient CreateBrowser(bool followRedirects = false) =>
        CreateClient(new() { BaseAddress = new Uri("https://stjaerspillet.dk"), AllowAutoRedirect = followRedirects, HandleCookies = true });

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}
