using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Application.Admin;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>
/// GET /api/v1/players, når kontoen er slettet: 401 med koden "konto-slettet". Appen sletter børnenes spil på det svar, så det
/// vigtigste er, at det ALDRIG kommer, når loginet blot er udløbet, logget ud eller spærret.
/// </summary>
public partial class DeletedAccountTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private const string Portal = "https://stjaerspillet.dk";
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 51000000;

    private sealed record Login(Guid Account, string Cookie);

    private async Task<Login> LogInAsync(string phone)
    {
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        var res = await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        var cookie = res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("stj_login=", StringComparison.Ordinal)).Split(';')[0];
        return new(await DbAsync(db => db.Accounts.Where(a => a.Phone == "+45" + phone).Select(a => a.Id).SingleAsync(Ct)), cookie);
    }
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string cookie)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new Uri(Portal), AllowAutoRedirect = false, HandleCookies = false });
        using var req = new HttpRequestMessage(method, "/api/v1" + path);
        req.Headers.Add("Cookie", cookie);
        req.Headers.Add("Origin", Portal);
        return await client.SendAsync(req, Ct);
    }

    /// <summary>Koden i et 401, eller null, når der ikke er nogen.</summary>
    private async Task<string?> CodeAsync(string cookie)
    {
        var res = await SendAsync(HttpMethod.Get, "/players", cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        using var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync(Ct));
        Assert.True(json.RootElement.TryGetProperty("fejl", out _));
        return json.RootElement.TryGetProperty("kode", out var code) ? code.GetString() : null;
    }

    private async Task<T> DbAsync<T>(Func<PortalDbContext, Task<T>> work)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<PortalDbContext>());
    }
    private async Task WithAsync<T>(Func<T, Task> work) where T : notnull
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<T>());
    }
    private Task DeleteAsync(Guid account) => WithAsync<AccountService>(async s => Assert.True(await s.DeleteAccountAsync(account, Ct)));
    private Task<int> RememberedAsync() => DbAsync(db => db.DeletedSessions.CountAsync(Ct));

    [Fact]
    public async Task Every_active_login_gets_the_answer_every_time_and_other_accounts_do_not()
    {
        var phone = NewPhone();
        var tablet = await LogInAsync(phone);
        var mobile = await LogInAsync(phone);
        var other = await LogInAsync(NewPhone());

        await DeleteAsync(tablet.Account);

        // To gange: bliver appen lukket midt i det, skal den kunne spørge igen
        foreach (var login in new[] { tablet, mobile, tablet, mobile })
            Assert.Equal("konto-slettet", await CodeAsync(login.Cookie));
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/players", other.Cookie)).StatusCode);

        // Samme mobilnummer igen er en ny konto, og det gamle login hører stadig til den slettede
        var again = await LogInAsync(phone);
        Assert.NotEqual(tablet.Account, again.Account);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/players", again.Cookie)).StatusCode);
        Assert.Equal("konto-slettet", await CodeAsync(tablet.Cookie));
    }

    [Fact]
    public async Task Logged_out_blocked_or_unreadable_logins_never_get_the_answer()
    {
        var before = await RememberedAsync();
        var phone = NewPhone();
        var loggedOut = await LogInAsync(phone);
        await SendAsync(HttpMethod.Delete, "/session", loggedOut.Cookie);
        Assert.Null(await CodeAsync(loggedOut.Cookie));

        var everywhere = await LogInAsync(NewPhone());
        await WithAsync<SessionService>(s => s.RevokeAllAsync(everywhere.Account, Ct));
        Assert.Null(await CodeAsync(everywhere.Cookie));

        var blocked = await LogInAsync(NewPhone());
        await WithAsync<AdminService>(async s => Assert.True(await s.SetBlockedAsync(blocked.Account, true, Ct)));
        Assert.Null(await CodeAsync(blocked.Cookie));

        Assert.Null(await CodeAsync("stj_login=ugyldig"));

        // Heller ikke, når kontoen slettes bagefter: de var ikke logget ind længere
        await DeleteAsync(loggedOut.Account);
        Assert.Null(await CodeAsync(loggedOut.Cookie));
        Assert.Equal(before, await RememberedAsync());
    }

    [Fact]
    public async Task An_expired_login_never_gets_the_answer_and_the_number_is_deleted_at_the_deadline()
    {
        var expired = await LogInAsync(NewPhone());
        factory.Clock.Advance(TimeSpan.FromDays(181));
        Assert.Null(await CodeAsync(expired.Cookie));
        await DeleteAsync(expired.Account);
        Assert.Null(await CodeAsync(expired.Cookie));

        var login = await LogInAsync(NewPhone());
        await DeleteAsync(login.Account);
        factory.Clock.Advance(TimeSpan.FromDays(179));
        await CleanAsync();
        Assert.Equal("konto-slettet", await CodeAsync(login.Cookie));

        factory.Clock.Advance(TimeSpan.FromDays(2));
        Assert.Null(await CodeAsync(login.Cookie));
        await CleanAsync();
        Assert.Equal(0, await RememberedAsync());
    }

    private Task CleanAsync() => factory.Services.GetServices<IHostedService>().OfType<RetentionService>().Single().CleanAsync(Ct);

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex CodeRegex();
}
