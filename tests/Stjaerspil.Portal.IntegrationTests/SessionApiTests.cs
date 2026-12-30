using System.Net;
using System.Text.RegularExpressions;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>DELETE /api/v1/session: log ud på denne enhed. Vigtigst: kun den ene session, og cookien virker ikke bagefter.</summary>
public partial class SessionApiTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private const string Portal = "https://stjaerspillet.dk";
    private const string Session = "/api/v1/session";
    private const string Players = "/api/v1/players";
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 50000000;
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();

    /// <summary>Logger ind og giver login-cookien, som appen gemmer den.</summary>
    private async Task<string> LogInAsync(string phone)
    {
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        var res = await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        return res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("stj_login=", StringComparison.Ordinal)).Split(';')[0];
    }

    /// <summary>Et kald som fra appen: kun de headere, der står her, og ingen cookie-krukke.</summary>
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? login, string? origin = Portal, string? player = null)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new Uri(Portal), AllowAutoRedirect = false, HandleCookies = false });
        using var req = new HttpRequestMessage(method, url);
        if (login is not null) req.Headers.Add("Cookie", login);
        if (origin is not null) req.Headers.Add("Origin", origin);
        if (player is not null) req.Headers.Add("X-Stjaer-Spiller", player);
        return await client.SendAsync(req, Ct);
    }

    private async Task<HttpStatusCode> PlayersAsync(string login) => (await SendAsync(HttpMethod.Get, Players, login)).StatusCode;

    private static async Task AssertLoggedOutAsync(HttpResponseMessage res)
    {
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Empty(await res.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var cookies = res.Headers.GetValues("Set-Cookie").ToList();
        foreach (var name in new[] { "stj_login", "stj_profil" })
        {
            var own = cookies.Where(c => c.StartsWith(name + "=", StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(own);
            Assert.All(own, c =>
            {
                Assert.StartsWith(name + "=;", c);
                Assert.Contains("expires=Thu, 01 Jan 1970", c);
                Assert.Contains("domain=.stjaerspillet.dk", c);
            });
        }
    }

    [Fact]
    public async Task Ends_only_the_session_of_the_call()
    {
        var phone = NewPhone();
        var tablet = await LogInAsync(phone);
        var mobile = await LogInAsync(phone);
        var other = await LogInAsync(NewPhone());

        await AssertLoggedOutAsync(await SendAsync(HttpMethod.Delete, Session, tablet));

        // Den gamle cookie virker heller ikke, hvis nogen har en kopi.
        Assert.Equal(HttpStatusCode.Unauthorized, await PlayersAsync(tablet));
        Assert.Equal(HttpStatusCode.OK, await PlayersAsync(mobile));
        Assert.Equal(HttpStatusCode.OK, await PlayersAsync(other));
    }

    [Fact]
    public async Task Same_answer_when_the_session_is_already_gone()
    {
        var login = await LogInAsync(NewPhone());
        await AssertLoggedOutAsync(await SendAsync(HttpMethod.Delete, Session, login));

        await AssertLoggedOutAsync(await SendAsync(HttpMethod.Delete, Session, login));
        await AssertLoggedOutAsync(await SendAsync(HttpMethod.Delete, Session, "stj_login=ugyldig"));
        await AssertLoggedOutAsync(await SendAsync(HttpMethod.Delete, Session, null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://eksempel.dk")]
    public async Task Requires_the_portals_origin(string? origin)
    {
        var login = await LogInAsync(NewPhone());

        var res = await SendAsync(HttpMethod.Delete, Session, login, origin);

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.False(res.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.OK, await PlayersAsync(login));
    }

    [Fact]
    public async Task Works_without_a_player_and_when_the_stated_player_is_gone()
    {
        // Ingen af de to konti har fået en profil endnu.
        var first = await LogInAsync(NewPhone());
        var second = await LogInAsync(NewPhone());

        await AssertLoggedOutAsync(await SendAsync(HttpMethod.Delete, Session, first));
        await AssertLoggedOutAsync(await SendAsync(HttpMethod.Delete, Session, second, player: Guid.NewGuid().ToString()));

        Assert.Equal(HttpStatusCode.Unauthorized, await PlayersAsync(first));
        Assert.Equal(HttpStatusCode.Unauthorized, await PlayersAsync(second));
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex CodeRegex();
}
