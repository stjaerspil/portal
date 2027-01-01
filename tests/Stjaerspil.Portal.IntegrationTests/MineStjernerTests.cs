using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Infrastructure.Persistence;
using Stjaerspil.Portal.Infrastructure.Sms;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Stjernerne (/api/v1/stars) og siden "Mine stjerner" med stjerner og bedste plads i hvert spil.</summary>
public partial class MineStjernerTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private static int _next = 71000000;
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>To spil på kortet. Hullets faste navn er "hole", selv om adressen er /spil/hullet/.</summary>
    private readonly WebApplicationFactory<Program> _app = factory.WithWebHostBuilder(b =>
    {
        b.UseSetting("FrontPage:Games:0:Place", "tavernaen");
        b.UseSetting("FrontPage:Games:0:Name", "Hullet");
        b.UseSetting("FrontPage:Games:0:Url", "/spil/hullet/");
        b.UseSetting("FrontPage:Games:1:Place", "kirken");
        b.UseSetting("FrontPage:Games:1:Name", "Hovedbrud");
        b.UseSetting("FrontPage:Games:1:Url", "/spil/hovedbrud/");
    });

    private HttpClient Browser() =>
        _app.CreateClient(new() { BaseAddress = new Uri("https://stjaerspillet.dk"), AllowAutoRedirect = false, HandleCookies = true });

    private async Task<HttpClient> PlayerAsync()
    {
        var phone = Interlocked.Increment(ref _next).ToString();
        var client = Browser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(_app.Services.GetRequiredService<FakeSmsGateway>().LastTo("+45" + phone)!.Text).Value;
        await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        await client.PostFormAsync("/profil/ny", new Dictionary<string, string> { ["FirstName"] = "Spiller", ["Avatar"] = "fox" }, Ct);
        return client;
    }

    private async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body, string game = "hole")
    {
        var req = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        req.Headers.Add("Origin", "https://stjaerspillet.dk");
        req.Headers.Add("X-Stjaer-Spil", game);
        return await client.SendAsync(req, Ct);
    }

    private async Task<int> StarsAsync(HttpClient client, int stars, string game = "hole")
    {
        var res = await PostAsync(client, "/api/v1/stars", new { stars }, game);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("stars").GetInt32();
    }

    [Fact]
    public async Task Stars_can_only_grow()
    {
        var client = await PlayerAsync();
        Assert.Equal(5, await StarsAsync(client, 5));
        Assert.Equal(5, await StarsAsync(client, 3));
        Assert.Equal(9, await StarsAsync(client, 9));
    }

    [Fact]
    public async Task Stars_need_login_and_a_valid_number()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync(Browser(), "/api/v1/stars", new { stars = 1 })).StatusCode);
        var client = await PlayerAsync();
        foreach (var body in new object[] { new { }, new { stars = -1 }, new { stars = 10_001 } })
            Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(client, "/api/v1/stars", body)).StatusCode);
    }

    [Fact]
    public async Task The_page_shows_the_sum_and_the_best_place_in_each_game()
    {
        var other = await PlayerAsync();
        var me = await PlayerAsync();
        // Bane 1: nummer 2. Bane 2: nummer 1. Den bedste plads vises.
        await PostAsync(other, "/api/v1/leaderboard", new { points = 900, level = 1 });
        await PostAsync(me, "/api/v1/leaderboard", new { points = 500, level = 1 });
        await PostAsync(other, "/api/v1/leaderboard", new { points = 100, level = 2 });
        await PostAsync(me, "/api/v1/leaderboard", new { points = 200, level = 2 });
        await StarsAsync(me, 12);
        await StarsAsync(me, 30, "hovedbrud");
        // Ikke på kortet: vises ikke og tælles ikke med.
        await StarsAsync(me, 100, "hemmeligt");

        var html = await me.GetStringAsync("/mine-stjerner", Ct);

        Assert.Contains("Spiller har 42 stjerner", html);
        Assert.Contains("aria-label=\"Hullet, plads nummer 1, 12 stjerner\"", html);
        Assert.Contains("aria-label=\"Stjær Hovedbrud, 30 stjerner\"", html);
        Assert.Equal(2, CardRegex().Count(html));
        // Den andens stjerner er private, og pladsen er 1 på bane 1.
        Assert.Contains("aria-label=\"Hullet, plads nummer 1\"", await other.GetStringAsync("/mine-stjerner", Ct));
    }

    [Fact]
    public async Task A_new_player_sees_zero_and_a_way_to_the_games_and_a_guest_must_log_in()
    {
        var html = await (await PlayerAsync()).GetStringAsync("/mine-stjerner", Ct);
        Assert.Contains("Spiller har 0 stjerner", html);
        Assert.Contains("aria-label=\"Find et spil\"", html);

        var guest = await Browser().GetAsync("/mine-stjerner", Ct);
        Assert.Equal(HttpStatusCode.Redirect, guest.StatusCode);
        Assert.Contains("/log-ind", guest.Headers.Location!.ToString());
    }

    [Fact]
    public async Task The_list_has_all_games_without_a_game_header_and_is_never_cached()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Browser().GetAsync("/api/v1/stars", Ct)).StatusCode);

        var client = await PlayerAsync();
        Assert.Equal("""{"items":[]}""", await client.GetStringAsync("/api/v1/stars", Ct));
        await StarsAsync(client, 4, "hovedbrud");
        await StarsAsync(client, 9, "kun-i-appen");
        await StarsAsync(client, 0, "ingen");
        await PostAsync(client, "/api/v1/leaderboard", new { points = 5 }, "kun-plads");

        var res = await client.GetAsync("/api/v1/stars", Ct);
        Assert.Contains("no-store", res.Headers.CacheControl?.ToString());
        Assert.Equal("""{"items":[{"game":"hovedbrud","rank":null,"stars":4},{"game":"kun-i-appen","rank":null,"stars":9},{"game":"kun-plads","rank":1,"stars":null}]}""",
            await res.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Deleting_the_account_removes_the_stars()
    {
        var client = await PlayerAsync();
        await StarsAsync(client, 7, "slettes");
        await using var scope = _app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var profileId = (await db.StarCounts.SingleAsync(s => s.Game == "slettes", Ct)).ProfileId;
        var accountId = (await db.Profiles.SingleAsync(p => p.Id == profileId, Ct)).AccountId;
        Assert.True(await scope.ServiceProvider.GetRequiredService<AccountService>().DeleteAccountAsync(accountId, Ct));
        Assert.False(await db.StarCounts.AnyAsync(s => s.Game == "slettes", Ct));
        // Login-cookien ligger der stadig, men åbner intet mere.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/stars", Ct)).StatusCode);
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex CodeRegex();

    [GeneratedRegex("data-testid=\"stjerner-kort\"")]
    private static partial Regex CardRegex();
}
