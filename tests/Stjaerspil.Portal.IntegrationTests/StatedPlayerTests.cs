using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>
/// X-Stjaer-Spiller (kaldet siger selv, hvilken spiller det gælder) og /api/v1/players (kontoens spillere).
/// Vigtigst: aldrig en andens spiller, aldrig den forkerte søskende, og aldrig voksen- eller adminrettigheder.
/// </summary>
public partial class StatedPlayerTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private const string Portal = "https://stjaerspillet.dk";
    private const string Saved = "/api/v1/gemt/gaard";
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 40000000;
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();

    private sealed record Family(HttpClient Client, string Phone, Guid Adult, Guid Fox, Guid Bear);

    private async Task<HttpClient> LogInAsync(string phone)
    {
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        return client;
    }

    /// <summary>En voksen og to børn. Den voksne er valgt på enheden.</summary>
    private async Task<Family> FamilyAsync(string? phone = null)
    {
        phone ??= NewPhone();
        var client = await LogInAsync(phone);
        await client.PostFormAsync("/profil/ny", new Dictionary<string, string>
        {
            ["FirstName"] = "Voksen", ["Avatar"] = "owl", ["BirthYear"] = "1981",
        }, Ct);
        foreach (var (name, avatar) in new[] { ("Barn Ræv", "fox"), ("Barn Bjørn", "bear") })
            await client.PostFormAsync("/profil/barn", new Dictionary<string, string>
            {
                ["FirstName"] = name, ["Avatar"] = avatar, ["BirthYear"] = "2019",
            }, Ct);
        var all = await DbAsync(db => db.Profiles.Where(p => db.Accounts.Any(a => a.Id == p.AccountId && a.Phone == "+45" + phone)).ToListAsync(Ct));
        Assert.Equal(3, all.Count);
        return new(client, phone, all.Single(p => p.IsOwner).Id, all.Single(p => p.FirstName == "Barn Ræv").Id, all.Single(p => p.FirstName == "Barn Bjørn").Id);
    }

    private Task ChooseAsync(HttpClient client, Guid player) =>
        client.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = player.ToString() }, Ct);

    private async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, string? player = null, object? body = null)
    {
        using var req = new HttpRequestMessage(method, url);
        req.Headers.Add("Origin", Portal);
        req.Headers.Add("X-Stjaer-Spil", "gaard");
        if (player is not null) req.Headers.TryAddWithoutValidation("X-Stjaer-Spiller", player);
        if (body is not null) req.Content = JsonContent.Create(body);
        return await client.SendAsync(req, Ct);
    }

    private Task<HttpResponseMessage> SaveAsync(HttpClient client, Guid? player, string value) =>
        SendAsync(client, HttpMethod.Put, Saved, player?.ToString(), new { data = value });

    private async Task<string?> SavedAsync(HttpClient client, Guid? player)
    {
        var res = await SendAsync(client, HttpMethod.Get, Saved, player?.ToString());
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        return (await OkAsync(res)).GetProperty("data").GetString();
    }

    private async Task<JsonElement> OkAsync(HttpResponseMessage res)
    {
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private async Task<JsonElement> MeAsync(HttpClient client, Guid? player = null) =>
        await OkAsync(await SendAsync(client, HttpMethod.Get, "/api/v1/mig", player?.ToString()));

    private async Task AssertUnknownPlayerAsync(HttpResponseMessage res)
    {
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal("ukendt-spiller", (await res.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("kode").GetString());
    }

    private async Task<T> DbAsync<T>(Func<PortalDbContext, Task<T>> work)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<PortalDbContext>());
    }

    // ---------- Hvem kaldet gælder ----------

    [Fact]
    public async Task Call_applies_to_the_stated_player_and_the_choice_on_the_device_is_untouched()
    {
        var f = await FamilyAsync();
        await ChooseAsync(f.Client, f.Fox);

        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(f.Client, f.Bear, "bjørn")).StatusCode);

        Assert.Equal("bjørn", await SavedAsync(f.Client, f.Bear));
        Assert.Null(await SavedAsync(f.Client, f.Fox));
        Assert.Equal(f.Bear, (await MeAsync(f.Client, f.Bear)).GetProperty("player").GetProperty("id").GetGuid());
        // Uden angivelse gælder stadig den valgte på enheden.
        Assert.Null(await SavedAsync(f.Client, null));
        Assert.Equal(f.Fox, (await MeAsync(f.Client)).GetProperty("player").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Siblings_at_the_same_time_never_mix_while_the_device_switches_player()
    {
        var f = await FamilyAsync();
        await ChooseAsync(f.Client, f.Fox);

        var saves = Enumerable.Range(0, 24).Select(i => i % 2 == 0 ? SaveAsync(f.Client, f.Fox, "ræv") : SaveAsync(f.Client, f.Bear, "bjørn")).ToList();
        await ChooseAsync(f.Client, f.Bear);
        Assert.All(await Task.WhenAll(saves), r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        Assert.Equal("ræv", await SavedAsync(f.Client, f.Fox));
        Assert.Equal("bjørn", await SavedAsync(f.Client, f.Bear));
        var versions = await DbAsync(db => db.SavedStates.Where(s => s.ProfileId == f.Fox || s.ProfileId == f.Bear).Select(s => s.Version).ToListAsync(Ct));
        Assert.Equal([12L, 12L], versions);
    }

    [Fact]
    public async Task Points_stars_and_rounds_go_to_the_stated_player()
    {
        var f = await FamilyAsync();
        var bear = f.Bear.ToString();
        await OkAsync(await SendAsync(f.Client, HttpMethod.Post, "/api/v1/leaderboard", bear, new { points = 77 }));
        await OkAsync(await SendAsync(f.Client, HttpMethod.Post, "/api/v1/stars", bear, new { stars = 5 }));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(f.Client, HttpMethod.Post, "/api/v1/rounds", bear, new { points = 9, device = Guid.NewGuid() })).StatusCode);

        Assert.Equal(f.Bear, await DbAsync(db => db.Scores.Where(s => s.Points == 77).Select(s => s.ProfileId).SingleAsync(Ct)));
        Assert.Equal(f.Bear, await DbAsync(db => db.StarCounts.Where(s => s.ProfileId == f.Bear || s.ProfileId == f.Adult).Select(s => s.ProfileId).SingleAsync(Ct)));
        Assert.Equal(f.Bear, await DbAsync(db => db.GameRounds.Where(r => r.Points == 9).Select(r => r.ProfileId).SingleAsync(Ct)));
    }

    [Fact]
    public async Task Own_stars_and_best_places_are_only_the_stated_players()
    {
        var f = await FamilyAsync();
        var other = await FamilyAsync();
        await ChooseAsync(f.Client, f.Fox);
        await OkAsync(await SendAsync(other.Client, HttpMethod.Post, "/api/v1/stars", other.Bear.ToString(), new { stars = 50 }));
        await OkAsync(await SendAsync(f.Client, HttpMethod.Post, "/api/v1/stars", f.Fox.ToString(), new { stars = 3 }));
        await OkAsync(await SendAsync(f.Client, HttpMethod.Post, "/api/v1/stars", f.Bear.ToString(), new { stars = 8 }));
        // Bjørnen er nummer 2 på bane 801 og nummer 1 på bane 802: den bedste plads gælder.
        foreach (var (player, points, level) in new[] { (f.Fox, 90, 801), (f.Bear, 40, 801), (f.Bear, 20, 802) })
            await OkAsync(await SendAsync(f.Client, HttpMethod.Post, "/api/v1/leaderboard", player.ToString(), new { points, level }));

        async Task<string> StarsAsync(Guid? player) =>
            (await OkAsync(await SendAsync(f.Client, HttpMethod.Get, "/api/v1/stars", player?.ToString()))).GetRawText();
        Assert.Equal("""{"items":[{"game":"gaard","rank":1,"stars":8}]}""", await StarsAsync(f.Bear));
        Assert.Equal("""{"items":[{"game":"gaard","rank":1,"stars":3}]}""", await StarsAsync(null));
        Assert.Equal("""{"items":[]}""", await StarsAsync(f.Adult));
    }

    // ---------- Forkert spiller ----------

    [Fact]
    public async Task Another_accounts_player_is_refused_everywhere_and_nothing_is_saved()
    {
        var mine = await FamilyAsync();
        var other = await FamilyAsync();
        await SaveAsync(other.Client, other.Fox, "privat");
        var id = other.Fox.ToString();

        await AssertUnknownPlayerAsync(await SaveAsync(mine.Client, other.Fox, "overskrevet"));
        foreach (var url in new[] { "/api/v1/mig", Saved, "/api/v1/gemt", "/api/v1/indhold", "/api/v1/vindue", "/api/v1/hilsner", "/api/v1/leaderboard", "/api/v1/stars" })
            await AssertUnknownPlayerAsync(await SendAsync(mine.Client, HttpMethod.Get, url, id));
        await AssertUnknownPlayerAsync(await SendAsync(mine.Client, HttpMethod.Delete, Saved, id));
        await AssertUnknownPlayerAsync(await SendAsync(mine.Client, HttpMethod.Post, "/api/v1/stars", id, new { stars = 1 }));
        await AssertUnknownPlayerAsync(await SendAsync(mine.Client, HttpMethod.Post, "/api/v1/rounds", id, new { points = 1, device = Guid.NewGuid() }));

        Assert.Equal("privat", await SavedAsync(other.Client, other.Fox));
        // Det må heller ikke lande hos den, der er valgt på enheden.
        Assert.Null(await SavedAsync(mine.Client, null));
    }

    [Fact]
    public async Task Deleted_player_is_refused_like_an_unknown_one_and_never_becomes_the_adult()
    {
        var f = await FamilyAsync();
        await SaveAsync(f.Client, f.Fox, "væk");
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var profiles = scope.ServiceProvider.GetRequiredService<ProfileService>();
            var account = await DbAsync(db => db.Profiles.Where(p => p.Id == f.Fox).Select(p => p.AccountId).SingleAsync(Ct));
            Assert.True(await profiles.DeleteChildAsync(account, f.Fox, Ct));
        }

        var deleted = await SaveAsync(f.Client, f.Fox, "igen");
        var unknown = await SaveAsync(f.Client, Guid.NewGuid(), "igen");
        await AssertUnknownPlayerAsync(deleted);
        Assert.Equal(await deleted.Content.ReadAsStringAsync(Ct), await unknown.Content.ReadAsStringAsync(Ct));
        Assert.Null(await SavedAsync(f.Client, f.Adult));
        Assert.Null(await SavedAsync(f.Client, null));

        // Listen kan stadig hentes med den gamle spiller i headeren, så appen kan komme videre.
        var list = await OkAsync(await SendAsync(f.Client, HttpMethod.Get, "/api/v1/players", f.Fox.ToString()));
        Assert.Equal([f.Adult, f.Bear], list.GetProperty("items").EnumerateArray().Select(p => p.GetProperty("id").GetGuid()));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("ikke-et-id")]
    public async Task Invalid_header_is_refused_and_never_falls_back_to_the_chosen_player(string player)
    {
        var f = await FamilyAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(f.Client, HttpMethod.Put, Saved, player, new { data = "x" })).StatusCode);
        Assert.Null(await SavedAsync(f.Client, null));
    }

    [Fact]
    public async Task Two_players_in_one_call_are_refused()
    {
        var f = await FamilyAsync();
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/mig");
        req.Headers.Add("X-Stjaer-Spiller", [f.Fox.ToString(), f.Bear.ToString()]);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Client.SendAsync(req, Ct)).StatusCode);
    }

    // ---------- Udlogget ----------

    [Fact]
    public async Task Without_login_a_stated_player_gives_nothing()
    {
        var f = await FamilyAsync();
        await SaveAsync(f.Client, f.Fox, "privat");
        // Logget ud på alle enheder fra en anden: her ligger login-cookien der stadig, men gælder ikke mere.
        var phone = await LogInAsync(f.Phone);
        Assert.Equal(HttpStatusCode.Redirect, (await phone.PostFormAsync("/min-side", new Dictionary<string, string>(), Ct, postUrl: "/log-ud?handler=Alle")).StatusCode);

        foreach (var client in new[] { f.Client, factory.CreateBrowser() })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(client, HttpMethod.Get, Saved, f.Fox.ToString())).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await SaveAsync(client, f.Fox, "ny")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(client, HttpMethod.Get, "/api/v1/players")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(client, HttpMethod.Get, "/api/v1/stars", f.Fox.ToString())).StatusCode);
            var me = await MeAsync(client, f.Fox);
            Assert.False(me.GetProperty("loggedIn").GetBoolean());
            Assert.Equal(JsonValueKind.Null, me.GetProperty("player").ValueKind);
        }
    }

    // ---------- Den voksnes profil ----------

    [Fact]
    public async Task Stating_the_adult_never_gives_admin_even_when_the_adult_is_chosen()
    {
        var f = await FamilyAsync(PortalFactory.AdminPhone[3..]);
        var other = await FamilyAsync();
        var created = await SendAsync(other.Client, HttpMethod.Post, "/api/v1/indhold", null, new { type = "bane", title = "Venter", data = 1 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var pending = "/api/v1/indhold/" + (await created.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();

        // Uden angivelse er admin som før.
        Assert.Equal("admin", (await MeAsync(f.Client)).GetProperty("roles")[0].GetString());
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(f.Client, HttpMethod.Get, pending)).StatusCode);

        var me = await MeAsync(f.Client, f.Adult);
        Assert.True(me.GetProperty("player").GetProperty("isAdult").GetBoolean());
        Assert.Empty(me.GetProperty("roles").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(f.Client, HttpMethod.Get, pending, f.Adult.ToString())).StatusCode);

        // Barnet er valgt på den voksnes enhed: headeren åbner ikke admin.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(f.Client, HttpMethod.Get, "/admin")).StatusCode);
        await ChooseAsync(f.Client, f.Fox);
        Assert.Equal(HttpStatusCode.Redirect, (await SendAsync(f.Client, HttpMethod.Get, "/admin", f.Adult.ToString())).StatusCode);
        Assert.Empty((await MeAsync(f.Client, f.Adult)).GetProperty("roles").EnumerateArray());
    }

    [Theory]
    [InlineData("/min-side")]
    [InlineData("/profil/barn")]
    public async Task Header_never_opens_an_adult_page_for_a_child(string page)
    {
        var f = await FamilyAsync();
        await ChooseAsync(f.Client, f.Fox);
        var res = await SendAsync(f.Client, HttpMethod.Get, page, f.Adult.ToString());
        Assert.StartsWith("/profil/vaelg", res.Headers.Location?.ToString());
    }

    // ---------- Listen ----------

    [Fact]
    public async Task List_has_only_what_the_choice_needs_and_only_the_own_account()
    {
        var f = await FamilyAsync();
        await FamilyAsync();
        var res = await SendAsync(f.Client, HttpMethod.Get, "/api/v1/players");
        Assert.Contains("no-store", res.Headers.CacheControl?.ToString());
        var list = await OkAsync(res);

        var items = list.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal([f.Adult, f.Fox, f.Bear], items.Select(p => p.GetProperty("id").GetGuid()));
        Assert.All(items, p => Assert.Equal(["id", "name", "figur", "isAdult"], p.EnumerateObject().Select(x => x.Name)));
        Assert.Equal([true, false, false], items.Select(p => p.GetProperty("isAdult").GetBoolean()));
        // Navnet er med, selv om det ikke må vises for andre. I selve spillet er det stadig skjult.
        Assert.Equal("Barn Ræv", items[1].GetProperty("name").GetString());
        Assert.Equal("/figur/fox-0-0-0-0.svg", items[1].GetProperty("figur").GetString());
        Assert.Equal(JsonValueKind.Null, (await MeAsync(f.Client, f.Fox)).GetProperty("player").GetProperty("name").ValueKind);

        var raw = list.GetRawText();
        Assert.DoesNotContain(f.Phone, raw);
        Assert.DoesNotContain("\"2019\"", raw);
        Assert.DoesNotContain(":2019", raw);
        Assert.DoesNotContain(":1981", raw);
    }

    [Fact]
    public async Task List_is_empty_before_the_first_profile()
    {
        var client = await LogInAsync(NewPhone());
        Assert.Empty((await OkAsync(await SendAsync(client, HttpMethod.Get, "/api/v1/players"))).GetProperty("items").EnumerateArray());
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex CodeRegex();
}
