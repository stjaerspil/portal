using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Play;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>
/// Gemt spiltilstand (/api/v1/gemt), vinduer (/api/v1/vindue) og hilsner (/api/v1/hilsner): privat/offentlig,
/// den voksnes og admins styring af synlighed, lofter, og at alt slettes med kontoen.
/// </summary>
public partial class PlayApiTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private const string Portal = "https://stjaerspillet.dk";
    private const string Game = "gaard";
    private const string OtherGame = "tog";
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 60000000;
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();

    // 1x1 PNG
    private const string Png = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    private async Task<HttpClient> SignInAsync(string phone, string name = "Spiller", bool nameShown = true)
    {
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        var res = await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        if (res.Headers.Location?.ToString().Contains("/profil/ny") == true)
            await client.PostFormAsync("/profil/ny", new Dictionary<string, string>
            {
                ["FirstName"] = name,
                ["Avatar"] = "fox",
                ["NameMayBeShown"] = nameShown ? "true" : "false",
            }, Ct);
        return client;
    }

    private Task<HttpClient> PlayerAsync(string name = "Spiller") => SignInAsync(NewPhone(), name);

    /// <summary>Som SDK'en på /spil/&lt;spil&gt;/: samme domæne, spillets navn i X-Stjaer-Spil.</summary>
    private static HttpRequestMessage Request(HttpMethod method, string url, object? body = null, string? game = Game)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Add("Origin", Portal);
        if (game is not null) req.Headers.Add("X-Stjaer-Spil", game);
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, object? body = null, string? game = Game) =>
        await client.SendAsync(Request(method, url, body, game), Ct);

    private async Task<JsonElement> JsonAsync(HttpClient client, string url, string? game = Game)
    {
        var res = await SendAsync(client, HttpMethod.Get, url, game: game);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private async Task<List<JsonElement>> ItemsAsync(HttpClient client, string url, string? game = Game) =>
        [.. (await JsonAsync(client, url, game)).GetProperty("items").EnumerateArray()];

    private async Task<Guid> ProfileIdAsync(HttpClient client) =>
        (await JsonAsync(client, "/api/v1/mig")).GetProperty("player").GetProperty("id").GetGuid();

    private async Task<Guid> ShowAsync(HttpClient client, object? data = null, string? preview = Png, string game = Game)
    {
        var res = await SendAsync(client, HttpMethod.Put, "/api/v1/vindue", new { data = data ?? new { ting = new[] { "mark", "lade" } }, preview }, game);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private async Task SetShowcaseVisibleAsync(HttpClient adult, Guid profileId, bool visible) =>
        Assert.Equal(HttpStatusCode.Redirect, (await adult.PostFormAsync($"/profil/ret/{profileId}", new Dictionary<string, string>
        {
            ["FirstName"] = "Spiller",
            ["Avatar"] = "fox",
            ["NameMayBeShown"] = "true",
            ["ShowcaseVisible"] = visible ? "true" : "false",
        }, Ct)).StatusCode);

    private async Task<T> DbAsync<T>(Func<PortalDbContext, Task<T>> work)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<PortalDbContext>());
    }

    // ---------- A: gemt spiltilstand ----------

    [Fact]
    public async Task Saved_state_round_trips_and_is_private_to_the_profile_and_the_game()
    {
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(alice, HttpMethod.Get, "/api/v1/gemt/gaard")).StatusCode);

        var saved = await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { niveau = 4, navn = "æøå" } });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(1, (await saved.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("version").GetInt64());

        var got = await JsonAsync(alice, "/api/v1/gemt/gaard");
        Assert.Equal(4, got.GetProperty("data").GetProperty("niveau").GetInt32());
        Assert.Equal("æøå", got.GetProperty("data").GetProperty("navn").GetString());
        Assert.Equal("gaard", got.GetProperty("name").GetString());

        // Overskriv: samme navn, ny version.
        await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { niveau = 5 } });
        got = await JsonAsync(alice, "/api/v1/gemt/gaard");
        Assert.Equal(5, got.GetProperty("data").GetProperty("niveau").GetInt32());
        Assert.Equal(2, got.GetProperty("version").GetInt64());

        var list = await ItemsAsync(alice, "/api/v1/gemt");
        Assert.Equal("gaard", Assert.Single(list).GetProperty("name").GetString());

        // En anden spiller og et andet spil ser intet.
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(bob, HttpMethod.Get, "/api/v1/gemt/gaard")).StatusCode);
        Assert.Empty(await ItemsAsync(bob, "/api/v1/gemt"));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(alice, HttpMethod.Get, "/api/v1/gemt/gaard", game: OtherGame)).StatusCode);

        // Intet havner i godkendelseskøen.
        Assert.Equal(0, await DbAsync(db => db.ContentItems.CountAsync(c => c.Game == Game, Ct)));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(alice, HttpMethod.Delete, "/api/v1/gemt/gaard")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(alice, HttpMethod.Get, "/api/v1/gemt/gaard")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(alice, HttpMethod.Delete, "/api/v1/gemt/gaard")).StatusCode);
    }

    [Fact]
    public async Task Saved_state_is_kept_per_child_profile()
    {
        var phone = NewPhone();
        var adult = await SignInAsync(phone);
        await adult.PostFormAsync("/profil/barn", new Dictionary<string, string> { ["FirstName"] = "Ida", ["Avatar"] = "cat" }, Ct);
        await SendAsync(adult, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { hvem = "voksen" } });

        var child = await SignInAsync(phone);
        var childId = await DbAsync(db => db.Profiles.Where(p => p.FirstName == "Ida" && !p.IsOwner)
            .OrderByDescending(p => p.CreatedAt).Select(p => p.Id).FirstAsync(Ct));
        await child.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = childId.ToString() }, Ct);
        Assert.Equal(childId, await ProfileIdAsync(child));

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(child, HttpMethod.Get, "/api/v1/gemt/gaard")).StatusCode);
        await SendAsync(child, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { hvem = "barn" } });
        Assert.Equal("barn", (await JsonAsync(child, "/api/v1/gemt/gaard")).GetProperty("data").GetProperty("hvem").GetString());
        Assert.Equal("voksen", (await JsonAsync(adult, "/api/v1/gemt/gaard")).GetProperty("data").GetProperty("hvem").GetString());
    }

    [Fact]
    public async Task Saved_state_requires_login_game_valid_name_and_data()
    {
        var anonymous = factory.CreateBrowser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(anonymous, HttpMethod.Get, "/api/v1/gemt")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(anonymous, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = 1 })).StatusCode);

        var alice = await PlayerAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Get, "/api/v1/gemt", game: null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/Min%20G%C3%A5rd", new { data = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/gaard", new { andet = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/" + new string('a', 33), new { data = 1 })).StatusCode);

        // Lige under 1 MB går, lige over gør ikke.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/stor",
            new { data = new string('x', SavedState.MaxDataBytes - 10) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/stor",
            new { data = new string('x', SavedState.MaxDataBytes) })).StatusCode);

        // En formular fra et fremmed sted kan ikke gemme.
        var foreign = new HttpRequestMessage(HttpMethod.Put, "/api/v1/gemt/gaard") { Content = JsonContent.Create(new { data = 1 }) };
        foreign.Headers.Add("Origin", "https://ond.example");
        foreign.Headers.Add("X-Stjaer-Spil", Game);
        Assert.Equal(HttpStatusCode.Forbidden, (await alice.SendAsync(foreign, Ct)).StatusCode);
    }

    [Fact]
    public async Task Saved_state_with_version_does_not_overwrite_a_newer_save_from_another_device()
    {
        var phone = NewPhone();
        var ipad = await SignInAsync(phone);
        var telefon = await SignInAsync(phone);

        // version 0 = "jeg tror ikke der findes noget".
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(ipad, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { n = 1 }, version = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(telefon, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { n = 99 }, version = 0 })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(telefon, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { n = 2 }, version = 1 })).StatusCode);
        var conflict = await SendAsync(ipad, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { n = 3 }, version = 1 });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(2, (await conflict.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("current").GetProperty("version").GetInt64());
        Assert.Equal(2, (await JsonAsync(ipad, "/api/v1/gemt/gaard")).GetProperty("data").GetProperty("n").GetInt32());

        // Uden version: sidste gemning vinder.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(ipad, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { n = 4 } })).StatusCode);
    }

    [Fact]
    public async Task Saved_state_has_a_limit_on_names_per_game()
    {
        var alice = await PlayerAsync();
        for (var i = 0; i < SavedState.MaxPerProfilePerGame; i++)
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Put, $"/api/v1/gemt/kort-{i}", new { data = i })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/kort-ny", new { data = 1 })).StatusCode);
        // Eksisterende kan stadig overskrives, og et andet spil har sit eget loft.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/kort-0", new { data = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/kort-ny", new { data = 1 }, OtherGame)).StatusCode);
    }

    [Fact]
    public async Task Concurrent_first_saves_do_not_fail_or_duplicate()
    {
        var alice = await PlayerAsync();
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
            SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = i })));
        Assert.All(results, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(8, (await JsonAsync(alice, "/api/v1/gemt/gaard")).GetProperty("version").GetInt64());

        var shows = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
            SendAsync(alice, HttpMethod.Put, "/api/v1/vindue", new { data = i })));
        Assert.All(shows, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Single(await ItemsAsync(alice, "/api/v1/vindue"), i => i.GetProperty("mine").GetBoolean());
    }

    // ---------- B: vinduer ----------

    [Fact]
    public async Task Showcase_is_visible_to_everyone_in_the_game_without_approval()
    {
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();
        var anonymous = factory.CreateBrowser();

        var id = await ShowAsync(alice);
        Assert.Equal(id, await ShowAsync(alice, new { ting = new[] { "mark", "lade", "ko" } }));  // overskriver: samme vindue

        var seen = (await ItemsAsync(bob, "/api/v1/vindue")).Single(i => i.GetProperty("id").GetGuid() == id);
        Assert.False(seen.GetProperty("mine").GetBoolean());
        Assert.Equal("fox", seen.GetProperty("creator").GetProperty("avatar").GetString());
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("data").ValueKind);
        Assert.False(seen.TryGetProperty("profileId", out _));
        Assert.NotEqual(await ProfileIdAsync(alice), id);
        Assert.Contains(await ItemsAsync(anonymous, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == id);
        Assert.True((await ItemsAsync(alice, "/api/v1/vindue")).Single(i => i.GetProperty("id").GetGuid() == id).GetProperty("mine").GetBoolean());

        var full = await JsonAsync(bob, $"/api/v1/vindue/{id}");
        Assert.Equal(3, full.GetProperty("data").GetProperty("ting").GetArrayLength());

        var image = await anonymous.GetAsync(new Uri(seen.GetProperty("previewUrl").GetString()!).PathAndQuery, Ct);
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);

        var mine = await JsonAsync(alice, "/api/v1/vindue/mit");
        Assert.Equal(id, mine.GetProperty("id").GetGuid());
        Assert.True(mine.GetProperty("visible").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(bob, HttpMethod.Get, "/api/v1/vindue/mit")).StatusCode);

        // Et andet spil har sine egne vinduer.
        Assert.DoesNotContain(await ItemsAsync(bob, "/api/v1/vindue", OtherGame), i => i.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(bob, HttpMethod.Get, $"/api/v1/vindue/{id}", game: OtherGame)).StatusCode);

        // Ingen godkendelseskø.
        Assert.Equal(0, await DbAsync(db => db.ContentItems.CountAsync(c => c.Game == Game, Ct)));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(alice, HttpMethod.Delete, "/api/v1/vindue")).StatusCode);
        Assert.DoesNotContain(await ItemsAsync(bob, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Showcase_requires_login_and_valid_data()
    {
        var anonymous = factory.CreateBrowser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(anonymous, HttpMethod.Put, "/api/v1/vindue", new { data = 1 })).StatusCode);
        var alice = await PlayerAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Put, "/api/v1/vindue", new { data = 1 }, game: null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Put, "/api/v1/vindue", new { preview = Png })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Put, "/api/v1/vindue", new { data = 1, preview = "data:text/html;base64,PGI+" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Put, "/api/v1/vindue",
            new { data = new string('x', Showcase.MaxDataBytes) })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Put, "/api/v1/vindue",
            new { data = new string('x', Showcase.MaxDataBytes - 10) })).StatusCode);
    }

    private async Task<bool> MayBeSeenAsync(HttpClient client) =>
        (await JsonAsync(client, "/api/v1/mig")).GetProperty("player").GetProperty("showcaseVisible").GetBoolean();

    [Fact]
    public async Task The_adult_can_turn_visibility_off_and_on_from_the_profile()
    {
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();
        var id = await ShowAsync(alice);
        var profileId = await ProfileIdAsync(alice);

        Assert.True(await MayBeSeenAsync(alice));
        Assert.Contains("data-testid=\"showcase-visible\"", await alice.GetStringAsync($"/profil/ret/{profileId}", Ct));
        await SetShowcaseVisibleAsync(alice, profileId, false);
        Assert.Contains("byggeri skjult for andre", await alice.GetStringAsync("/min-side", Ct));

        Assert.DoesNotContain(await ItemsAsync(bob, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(bob, HttpMethod.Get, $"/api/v1/vindue/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/v1/vindue/{id}/billede", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(bob, HttpMethod.Post, $"/api/v1/vindue/{id}/hilsen", new { code = "hjerte" })).StatusCode);

        // Ejeren ser og gemmer stadig sit eget, og får at vide at det er skjult. Spillet får det at vide, også før der er et vindue.
        Assert.False(await MayBeSeenAsync(alice));
        Assert.False((await JsonAsync(alice, "/api/v1/vindue/mit")).GetProperty("visible").GetBoolean());
        Assert.Equal(id, await ShowAsync(alice));
        Assert.Contains(await ItemsAsync(alice, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == id);

        await SetShowcaseVisibleAsync(alice, profileId, true);
        Assert.Contains(await ItemsAsync(bob, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Hidden_farms_are_deleted_but_nothing_else()
    {
        async Task<(HttpClient Client, Guid Id, Guid Profile)> FarmAsync(bool visible)
        {
            var client = await PlayerAsync();
            var id = await ShowAsync(client);
            var profile = await ProfileIdAsync(client);
            if (!visible) await SetShowcaseVisibleAsync(client, profile, false);
            return (client, id, profile);
        }
        async Task CleanAsync()
        {
            await using var scope = factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ShowcaseService>().DeleteHiddenFarmsAsync(Ct);
        }
        Task<bool> ExistsAsync(Guid id) => DbAsync(db => db.Showcases.AnyAsync(s => s.Id == id, Ct));

        var shown = await FarmAsync(true);
        var hidden = await FarmAsync(false);
        await SendAsync(hidden.Client, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = new { niveau = 4 } });
        await SendAsync(hidden.Client, HttpMethod.Put, "/api/v1/vindue", new { data = new { a = 1 } }, OtherGame);

        // Et hjerte, barnet ikke har hentet endnu, og en gård, admin har skjult
        var greeted = await FarmAsync(true);
        Assert.True((await SendAsync(shown.Client, HttpMethod.Post, $"/api/v1/vindue/{greeted.Id}/hilsen", new { code = "hjerte" })).IsSuccessStatusCode);
        await SetShowcaseVisibleAsync(greeted.Client, greeted.Profile, false);
        var moderated = await FarmAsync(false);
        await DbAsync(db => db.Showcases.Where(s => s.Id == moderated.Id).ExecuteUpdateAsync(u => u.SetProperty(s => s.HiddenAt, factory.Clock.GetUtcNow()), Ct));

        await CleanAsync();
        Assert.False(await ExistsAsync(hidden.Id));
        Assert.True(await ExistsAsync(shown.Id));
        Assert.True(await ExistsAsync(greeted.Id));
        Assert.True(await ExistsAsync(moderated.Id));
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(hidden.Client, HttpMethod.Get, "/api/v1/gemt/gaard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(hidden.Client, HttpMethod.Get, "/api/v1/vindue/mit", game: OtherGame)).StatusCode);

        // Når hilsnen er udløbet og slettet, går gården også
        await DbAsync(db => db.Greetings.Where(g => g.ShowcaseId == greeted.Id).ExecuteDeleteAsync(Ct));
        await CleanAsync();
        Assert.False(await ExistsAsync(greeted.Id));

        // Slår den voksne det til igen, kan gården sendes på ny
        await SetShowcaseVisibleAsync(hidden.Client, hidden.Profile, true);
        var again = await ShowAsync(hidden.Client);
        Assert.Contains(await ItemsAsync(shown.Client, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == again);
    }

    [Fact]
    public async Task New_profiles_are_visible_by_default_and_the_choice_can_be_made_when_adding_a_child()
    {
        var adult = await PlayerAsync();
        await adult.PostFormAsync("/profil/barn", new Dictionary<string, string> { ["FirstName"] = "Synlig", ["Avatar"] = "cat" }, Ct);
        await adult.PostFormAsync("/profil/barn", new Dictionary<string, string>
            { ["FirstName"] = "Skjult", ["Avatar"] = "cat", ["ShowcaseVisible"] = "false" }, Ct);
        var adultId = await ProfileIdAsync(adult);
        var accountId = await DbAsync(async db => (await db.Profiles.SingleAsync(p => p.Id == adultId, Ct)).AccountId);
        var profiles = await DbAsync(db => db.Profiles.Where(p => p.AccountId == accountId).ToListAsync(Ct));
        Assert.True(profiles.Single(p => p.IsOwner).ShowcaseVisible);
        Assert.True(profiles.Single(p => p.FirstName == "Synlig").ShowcaseVisible);
        Assert.False(profiles.Single(p => p.FirstName == "Skjult").ShowcaseVisible);
    }

    [Fact]
    public async Task Admin_can_hide_a_showcase_and_show_it_again()
    {
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();
        var id = await ShowAsync(alice);

        Assert.NotEqual(HttpStatusCode.OK, (await bob.GetAsync("/admin/vinduer", Ct)).StatusCode);

        var admin = await SignInAsync(PortalFactory.AdminPhone[3..], "Admin");
        var page = await admin.GetStringAsync("/admin/vinduer", Ct);
        Assert.Contains("data-testid=\"showcase-item\"", page);
        Assert.Equal("image/png", (await admin.GetAsync($"/admin/vinduer?handler=Billede&id={id}", Ct)).Content.Headers.ContentType?.MediaType);

        await admin.PostFormAsync("/admin/vinduer", new Dictionary<string, string> { ["hidden"] = "true" }, Ct, $"/admin/vinduer?handler=Hide&id={id}");
        Assert.DoesNotContain(await ItemsAsync(bob, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(bob, HttpMethod.Get, $"/api/v1/vindue/{id}")).StatusCode);
        Assert.False((await JsonAsync(alice, "/api/v1/vindue/mit")).GetProperty("visible").GetBoolean());
        // En ny gemning ophæver ikke admins valg.
        await ShowAsync(alice);
        Assert.DoesNotContain(await ItemsAsync(bob, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == id);
        Assert.Contains("data-testid=\"hidden\"", await admin.GetStringAsync("/admin/vinduer", Ct));

        await admin.PostFormAsync("/admin/vinduer", new Dictionary<string, string> { ["hidden"] = "false" }, Ct, $"/admin/vinduer?handler=Hide&id={id}");
        Assert.Contains(await ItemsAsync(bob, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Others_see_the_name_only_when_admin_has_approved_that_name()
    {
        var alice = await PlayerAsync("Alice");
        var bob = await PlayerAsync();
        var id = await ShowAsync(alice);

        JsonElement Creator(List<JsonElement> items) => items.Single(i => i.GetProperty("id").GetGuid() == id).GetProperty("creator");
        Assert.Equal(JsonValueKind.Null, Creator(await ItemsAsync(bob, "/api/v1/vindue")).GetProperty("name").ValueKind);
        Assert.Equal("Alice", Creator(await ItemsAsync(alice, "/api/v1/vindue")).GetProperty("name").GetString());

        // Admin godkender en bane med navnet "Alice": nu må navnet også stå på vinduet.
        var profileId = await ProfileIdAsync(alice);
        await DbAsync(async db =>
        {
            var accountId = (await db.Profiles.SingleAsync(p => p.Id == profileId, Ct)).AccountId;
            var item = new ContentItem("aos", "bane", profileId, accountId, "Bane", "{}", null, DateTimeOffset.UtcNow);
            item.Approve(DateTimeOffset.UtcNow, "Alice");
            db.ContentItems.Add(item);
            return await db.SaveChangesAsync(Ct);
        });
        Assert.Equal("Alice", Creator(await ItemsAsync(bob, "/api/v1/vindue")).GetProperty("name").GetString());

        // Omdøbt til noget, admin ikke har set: navnet forsvinder igen for andre.
        await alice.PostFormAsync($"/profil/ret/{profileId}", new Dictionary<string, string>
            { ["FirstName"] = "Noget andet", ["Avatar"] = "fox", ["NameMayBeShown"] = "true" }, Ct);
        Assert.Equal(JsonValueKind.Null, Creator(await ItemsAsync(bob, "/api/v1/vindue")).GetProperty("name").ValueKind);
    }

    [Fact]
    public async Task Showcase_can_be_saved_60_times_a_day()
    {
        var alice = await PlayerAsync();
        for (var i = 0; i < Showcase.MaxUpdatesPerDay; i++)
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Put, "/api/v1/vindue", new { data = i })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SendAsync(alice, HttpMethod.Put, "/api/v1/vindue", new { data = 99 })).StatusCode);
        Assert.Equal(Showcase.MaxUpdatesPerDay - 1, (await JsonAsync(alice, "/api/v1/vindue/mit")).GetProperty("data").GetInt32());

        factory.Clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(alice, HttpMethod.Put, "/api/v1/vindue", new { data = 100 })).StatusCode);
    }

    // ---------- C: hilsner ----------

    [Fact]
    public async Task A_greeting_reaches_the_owner_once_per_sender_per_day()
    {
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();
        var carl = await PlayerAsync();
        var aliceWindow = await ShowAsync(alice);
        var bobWindow = await ShowAsync(bob);

        Assert.Empty(await ItemsAsync(alice, "/api/v1/hilsner"));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(bob, HttpMethod.Post, $"/api/v1/vindue/{aliceWindow}/hilsen", new { code = "vand:mark-3" })).StatusCode);
        // Samme dag: hverken samme eller en anden hilsen til samme vindue.
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SendAsync(bob, HttpMethod.Post, $"/api/v1/vindue/{aliceWindow}/hilsen", new { code = "vand:mark-3" })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SendAsync(bob, HttpMethod.Post, $"/api/v1/vindue/{aliceWindow}/hilsen", new { code = "hjerte" })).StatusCode);
        // Men gerne til en anden, og andre gerne til Alice. (Testens ur står stille: ryk det, så rækkefølgen er entydig.)
        factory.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(carl, HttpMethod.Post, $"/api/v1/vindue/{aliceWindow}/hilsen", new { code = "hjerte" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(carl, HttpMethod.Post, $"/api/v1/vindue/{bobWindow}/hilsen", new { code = "blomst" })).StatusCode);

        var received = await ItemsAsync(alice, "/api/v1/hilsner");
        Assert.Equal(["vand:mark-3", "hjerte"], received.Select(g => g.GetProperty("code").GetString()));
        Assert.Equal("fox", received[0].GetProperty("from").GetProperty("avatar").GetString());
        // Bob har selv et vindue (til genbesøg), Carl har ikke.
        Assert.Equal(bobWindow, received[0].GetProperty("fromShowcaseId").GetGuid());
        Assert.Equal(JsonValueKind.Null, received[1].GetProperty("fromShowcaseId").ValueKind);
        Assert.False(received[0].TryGetProperty("senderProfileId", out _));

        // "Siden sidst": kun dem efter den sidst sete.
        var after = await ItemsAsync(alice, $"/api/v1/hilsner?efter={received[0].GetProperty("id").GetGuid()}");
        Assert.Equal("hjerte", Assert.Single(after).GetProperty("code").GetString());
        Assert.Empty(await ItemsAsync(alice, $"/api/v1/hilsner?efter={received[1].GetProperty("id").GetGuid()}"));
        // Ukendt id: alle kommer igen.
        Assert.Equal(2, (await ItemsAsync(alice, $"/api/v1/hilsner?efter={Guid.NewGuid()}")).Count);

        // Kun modtageren ser dem, og kun i det spil.
        Assert.Single(await ItemsAsync(bob, "/api/v1/hilsner"));
        Assert.Empty(await ItemsAsync(carl, "/api/v1/hilsner"));
        Assert.Empty(await ItemsAsync(alice, "/api/v1/hilsner", OtherGame));

        // Næste dag må Bob igen. Efter 14 dage er de gamle væk.
        factory.Clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(bob, HttpMethod.Post, $"/api/v1/vindue/{aliceWindow}/hilsen", new { code = "hjerte" })).StatusCode);
        Assert.Equal(3, (await ItemsAsync(alice, "/api/v1/hilsner")).Count);
        factory.Clock.Advance(TimeSpan.FromDays(Greeting.RetentionDays - 0.5));
        Assert.Equal("hjerte", Assert.Single(await ItemsAsync(alice, "/api/v1/hilsner")).GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_greeting_must_be_a_fixed_code_from_a_logged_in_player_to_someone_else()
    {
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();
        var id = await ShowAsync(alice);
        var url = $"/api/v1/vindue/{id}/hilsen";

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(factory.CreateBrowser(), HttpMethod.Post, url, new { code = "hjerte" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(factory.CreateBrowser(), HttpMethod.Get, "/api/v1/hilsner")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(alice, HttpMethod.Post, url, new { code = "hjerte" })).StatusCode);
        foreach (var bad in new[] { "Hej med dig", "hej!", "", "æble", ":hjerte", "vand:", "vand::mark", new string('a', 33) })
            Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(bob, HttpMethod.Post, url, new { code = bad })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(bob, HttpMethod.Post, url, new { andet = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(bob, HttpMethod.Post, $"/api/v1/vindue/{Guid.NewGuid()}/hilsen", new { code = "hjerte" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(bob, HttpMethod.Post, url, new { code = "hjerte" }, OtherGame)).StatusCode);
        Assert.Empty(await ItemsAsync(alice, "/api/v1/hilsner"));
    }

    // ---------- sletning ----------

    [Fact]
    public async Task Deleting_the_account_removes_saved_states_showcases_and_greetings()
    {
        var alice = await PlayerAsync();
        var bob = await PlayerAsync();
        var aliceWindow = await ShowAsync(alice);
        var bobWindow = await ShowAsync(bob);
        await SendAsync(alice, HttpMethod.Put, "/api/v1/gemt/gaard", new { data = 1 });
        await SendAsync(alice, HttpMethod.Post, $"/api/v1/vindue/{bobWindow}/hilsen", new { code = "hjerte" });
        await SendAsync(bob, HttpMethod.Post, $"/api/v1/vindue/{aliceWindow}/hilsen", new { code = "hjerte" });
        var profileId = await ProfileIdAsync(alice);
        var accountId = await DbAsync(async db => (await db.Profiles.SingleAsync(p => p.Id == profileId, Ct)).AccountId);

        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.True(await scope.ServiceProvider.GetRequiredService<AccountService>().DeleteAccountAsync(accountId, Ct));

        Assert.Equal(0, await DbAsync(db => db.SavedStates.CountAsync(s => s.ProfileId == profileId, Ct)));
        Assert.Equal(0, await DbAsync(db => db.Showcases.CountAsync(s => s.ProfileId == profileId, Ct)));
        Assert.Equal(0, await DbAsync(db => db.Greetings.CountAsync(g => g.SenderProfileId == profileId || g.ShowcaseId == aliceWindow, Ct)));
        Assert.DoesNotContain(await ItemsAsync(bob, "/api/v1/vindue"), i => i.GetProperty("id").GetGuid() == aliceWindow);
        Assert.Empty(await ItemsAsync(bob, "/api/v1/hilsner"));
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();
}
