using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Admin-siderne: kun admin med egen profil aktiv; godkend, afvis, skjul, data, spær og SMS-forbrug.</summary>
public partial class AdminTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    // Spillet "bane" på /spil/bane/: portalens egen Origin og X-Stjaer-Spil.
    private const string Game = "bane";
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 70000000;
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();
    private static readonly string AdminLocal = PortalFactory.AdminPhone[3..];

    private string LastCode(string phone) => CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;

    private async Task<HttpClient> SignInAsync(string phone, params string[] children)
    {
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var res = await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = LastCode(phone) }, Ct);
        if (res.Headers.Location?.ToString().Contains("/profil/ny") == true)
            await client.PostFormAsync("/profil/ny", new Dictionary<string, string> { ["FirstName"] = "Voksen", ["Avatar"] = "bear" }, Ct);
        foreach (var child in children)
            await client.PostFormAsync("/profil/barn", new Dictionary<string, string> { ["FirstName"] = child, ["Avatar"] = "fox" }, Ct);
        return client;
    }

    // Admin-nummeret må kun få 3 SMS i timen, så alle tests deler én indlogget admin (testene i en klasse kører efter hinanden).
    private static HttpClient? _admin;
    private async Task<HttpClient> AdminAsync() => _admin ??= await SignInAsync(AdminLocal);

    private async Task<Guid> SaveAsync(HttpClient client, string title, object? data = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/indhold")
        {
            Content = JsonContent.Create(new { type = "bane", title, data = data ?? new { felter = new[] { 1, 2 } } }),
        };
        req.Headers.Add("Origin", "https://stjaerspillet.dk"); req.Headers.Add("X-Stjaer-Spil", Game);
        var res = await client.SendAsync(req, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private async Task<ContentItem> ItemAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PortalDbContext>().ContentItems.AsNoTracking().SingleAsync(c => c.Id == id, Ct);
    }

    /// <summary>Versionen admin så, læst fra køens skjulte felt for netop dette indhold.</summary>
    private async Task<string> VersionAsync(HttpClient admin, Guid id)
    {
        var html = await admin.GetStringAsync("/admin", Ct);
        var form = Regex.Match(html, $"action=\"/admin\\?id={id}&amp;handler=Review\".*?name=\"version\" value=\"(\\d+)\"", RegexOptions.Singleline);
        Assert.True(form.Success, "Indholdet er ikke i køen");
        return form.Groups[1].Value;
    }

    private Task<HttpResponseMessage> ReviewAsync(HttpClient admin, Guid id, string action, string version, string note = "") =>
        admin.PostFormAsync("/admin", new Dictionary<string, string> { ["action"] = action, ["version"] = version, ["note"] = note },
            Ct, $"/admin?handler=Review&id={id}");

    [Theory]
    [InlineData("/admin")]
    [InlineData("/admin/brugere")]
    [InlineData("/admin/sms")]
    [InlineData("/admin/runder")]
    [InlineData("/admin/statistik")]
    public async Task Admin_pages_require_login(string path)
    {
        var res = await factory.CreateBrowser().GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("/log-ind", res.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("/admin")]
    [InlineData("/admin/brugere")]
    [InlineData("/admin/sms")]
    [InlineData("/admin/runder")]
    [InlineData("/admin/statistik")]
    public async Task Admin_pages_are_closed_to_other_adults(string path)
    {
        var client = await SignInAsync(NewPhone());
        var res = await client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.DoesNotContain("/admin", res.Headers.Location!.ToString().Replace("ReturnUrl=%2Fadmin", ""));
        Assert.DoesNotContain("Admin", await client.GetStringAsync("/", Ct));
    }

    [Fact]
    public async Task Non_admin_cannot_post_a_review()
    {
        var player = await SignInAsync(NewPhone());
        var id = await SaveAsync(player, "Snydeforsøg");
        var version = (await ItemAsync(id)).UpdatedAt.UtcTicks / 10;
        // Brug Min side's token; admin-handleren må ikke tage imod den.
        var res = await player.PostFormAsync("/min-side", new Dictionary<string, string> { ["action"] = "godkend", ["version"] = version.ToString() },
            Ct, $"/admin?handler=Review&id={id}");
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal(ContentStatus.Pending, (await ItemAsync(id)).Status);
    }

    [Fact]
    public async Task Admin_playing_as_a_child_is_sent_to_choose_player()
    {
        factory.Clock.Advance(TimeSpan.FromMinutes(61)); // ny SMS til admin-nummeret uden at ramme timeloftet
        var admin = await SignInAsync(AdminLocal, "Adminbarn");
        // Den nyeste profil (barnet) er valgt efter oprettelse? Vælg barnet eksplicit.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            var child = await db.Profiles.Where(p => p.FirstName == "Adminbarn").Select(p => p.Id).FirstAsync(Ct);
            await admin.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = child.ToString() }, Ct);
        }
        var res = await admin.GetAsync("/admin", Ct);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.StartsWith("/profil/vaelg", res.Headers.Location!.ToString());
        Assert.DoesNotContain("href=\"/admin\"", await admin.GetStringAsync("/", Ct));
    }

    [Fact]
    public async Task Admin_approves_and_other_players_then_see_it()
    {
        var player = await SignInAsync(NewPhone());
        var id = await SaveAsync(player, "Godkend mig");
        var admin = await AdminAsync();
        Assert.Contains("href=\"/admin\"", await admin.GetStringAsync("/", Ct));

        var html = await admin.GetStringAsync("/admin", Ct);
        Assert.Contains("Godkend mig", html);
        Assert.Contains("Voksen (voksen)", html);

        var res = await ReviewAsync(admin, id, "godkend", await VersionAsync(admin, id));
        Assert.Equal("/admin?besked=godkendt", res.Headers.Location!.ToString());
        Assert.Equal(ContentStatus.Approved, (await ItemAsync(id)).Status);

        var other = await SignInAsync(NewPhone());
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/indhold?type=bane");
        req.Headers.Add("Origin", "https://stjaerspillet.dk"); req.Headers.Add("X-Stjaer-Spil", Game);
        var list = await (await other.SendAsync(req, Ct)).Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Contains(list.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Admin_rejects_with_note_that_the_creator_sees()
    {
        var player = await SignInAsync(NewPhone());
        var id = await SaveAsync(player, "Afvis mig");
        var admin = await AdminAsync();
        await ReviewAsync(admin, id, "afvis", await VersionAsync(admin, id), "Lidt for svær");
        var item = await ItemAsync(id);
        Assert.Equal(ContentStatus.Rejected, item.Status);
        Assert.Equal("Lidt for svær", item.ReviewNote);
    }

    [Fact]
    public async Task Review_is_refused_if_the_creator_changed_it_meanwhile()
    {
        var player = await SignInAsync(NewPhone());
        var id = await SaveAsync(player, "Før");
        var admin = await AdminAsync();
        var version = await VersionAsync(admin, id);

        factory.Clock.Advance(TimeSpan.FromSeconds(1));
        var put = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/indhold/{id}")
        {
            Content = JsonContent.Create(new { type = "bane", title = "Efter", data = new { ondt = true } }),
        };
        put.Headers.Add("Origin", "https://stjaerspillet.dk"); put.Headers.Add("X-Stjaer-Spil", Game);
        Assert.Equal(HttpStatusCode.OK, (await player.SendAsync(put, Ct)).StatusCode);

        var res = await ReviewAsync(admin, id, "godkend", version);
        Assert.Equal("/admin?besked=aendret", res.Headers.Location!.ToString());
        Assert.Equal(ContentStatus.Pending, (await ItemAsync(id)).Status);
    }

    [Fact]
    public async Task Admin_can_hide_approved_content()
    {
        var player = await SignInAsync(NewPhone());
        var id = await SaveAsync(player, "Skjul mig");
        var admin = await AdminAsync();
        await ReviewAsync(admin, id, "godkend", await VersionAsync(admin, id));

        var html = await admin.GetStringAsync("/admin", Ct);
        var version = Regex.Match(html, $"action=\"/admin\\?id={id}&amp;handler=Review\".*?name=\"version\" value=\"(\\d+)\"", RegexOptions.Singleline).Groups[1].Value;
        await ReviewAsync(admin, id, "skjul", version);
        Assert.Equal(ContentStatus.Hidden, (await ItemAsync(id)).Status);

        // En gammel "Godkend"-formular kan ikke godkende det skjulte igen.
        var stale = await ReviewAsync(admin, id, "godkend", version);
        Assert.Equal("/admin?besked=aendret", stale.Headers.Location!.ToString());
        Assert.Equal(ContentStatus.Hidden, (await ItemAsync(id)).Status);
    }

    [Fact]
    public async Task Unknown_action_is_rejected()
    {
        var player = await SignInAsync(NewPhone());
        var id = await SaveAsync(player, "Ukendt");
        var admin = await AdminAsync();
        var res = await ReviewAsync(admin, id, "slet-alt", await VersionAsync(admin, id));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Data_page_shows_json_encoded()
    {
        var player = await SignInAsync(NewPhone());
        var id = await SaveAsync(player, "<b>Fed</b>", new { tekst = "<script>alert(1)</script>", navn = "Ærø" });
        var admin = await AdminAsync();
        var html = await admin.GetStringAsync($"/admin/indhold/{id}", Ct);
        Assert.DoesNotContain("<script>alert", html);
        Assert.DoesNotContain("<b>Fed</b>", html);
        Assert.Contains("&quot;tekst&quot;", html);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.Contains("Ærø", html); // æøå vises som tegn, ikke som \u00C6
        // Ukendt handler falder tilbage til OnGet (ingen fejl).
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/admin/indhold/{id}?handler=x", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/admin/indhold/{Guid.NewGuid()}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Blocking_logs_the_account_out_and_stops_login_until_unblocked()
    {
        var phone = NewPhone();
        var player = await SignInAsync(phone);
        var admin = await AdminAsync();

        var search = await admin.PostFormAsync("/admin/brugere", new Dictionary<string, string> { ["q"] = phone }, Ct, "/admin/brugere?handler=Search");
        var list = await search.Content.ReadAsStringAsync(Ct);
        Assert.Contains("******" + phone[^2..], list);
        Assert.DoesNotContain(phone, list);
        Assert.Single(Regex.Matches(list, "data-testid=\"account-row\""));
        var accountId = Regex.Match(list, "action=\"/admin/brugere\\?id=([0-9a-f-]+)&amp;handler=Block\"").Groups[1].Value;

        var res = await admin.PostFormAsync("/admin/brugere", new Dictionary<string, string> { ["blocked"] = "true" }, Ct,
            $"/admin/brugere?handler=Block&id={accountId}");
        Assert.Equal("/admin/brugere?besked=spaerret", res.Headers.Location!.ToString());

        var me = await player.GetFromJsonAsync<JsonElement>("/api/v1/mig", Ct);
        Assert.False(me.GetProperty("loggedIn").GetBoolean());

        await admin.PostFormAsync("/admin/brugere", new Dictionary<string, string> { ["blocked"] = "false" }, Ct,
            $"/admin/brugere?handler=Block&id={accountId}");
        // Gamle logins vågner ikke igen efter ophævelse.
        Assert.False((await player.GetFromJsonAsync<JsonElement>("/api/v1/mig", Ct)).GetProperty("loggedIn").GetBoolean());
        var again = await SignInAsync(phone);
        Assert.True((await again.GetFromJsonAsync<JsonElement>("/api/v1/mig", Ct)).GetProperty("loggedIn").GetBoolean());
    }

    [Fact]
    public async Task Admin_account_cannot_be_blocked()
    {
        var admin = await AdminAsync();
        Guid adminId;
        await using (var scope = factory.Services.CreateAsyncScope())
            adminId = await scope.ServiceProvider.GetRequiredService<PortalDbContext>().Accounts
                .Where(a => a.Phone == PortalFactory.AdminPhone).Select(a => a.Id).SingleAsync(Ct);
        var res = await admin.PostFormAsync("/admin/brugere", new Dictionary<string, string> { ["blocked"] = "true" }, Ct,
            $"/admin/brugere?handler=Block&id={adminId}");
        Assert.Equal("/admin/brugere?besked=fejl", res.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Sms_page_shows_usage_without_phone_numbers()
    {
        var phone = NewPhone();
        await SignInAsync(phone);
        var admin = await AdminAsync();
        var html = await admin.GetStringAsync("/admin/sms", Ct);
        Assert.Contains("Loginkode", html);
        Assert.Contains("Seneste døgn", html);
        Assert.DoesNotContain(phone, html);
    }

    [Fact]
    public async Task Rounds_page_shows_rounds_per_game_and_level()
    {
        var guest = factory.CreateBrowser();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rounds")
        {
            Content = System.Net.Http.Json.JsonContent.Create(new { level = 3, points = 1234, trophy = "guld", device = Guid.NewGuid() }),
        };
        req.Headers.Add("Origin", "https://stjaerspillet.dk"); req.Headers.Add("X-Stjaer-Spil", "admin-runder");
        Assert.Equal(HttpStatusCode.NoContent, (await guest.SendAsync(req, Ct)).StatusCode);

        var html = WebUtility.HtmlDecode(await (await AdminAsync()).GetStringAsync("/admin/runder", Ct));
        Assert.Contains("<td data-label=\"Spil\">admin-runder</td><td data-label=\"Bane\">3</td><td data-label=\"Runder\">1</td><td data-label=\"Enheder på hjemmesiden\">1</td>"
            + "<td data-label=\"Spillere på hjemmesiden\">0</td><td data-label=\"Median\">1234</td><td data-label=\"90 %\">1234</td><td data-label=\"Pokaler\">guld 1</td>", html);
    }

    [Fact]
    public async Task Statistics_page_shows_time_visits_and_devices_with_and_without_login()
    {
        var admin = await AdminAsync();
        async Task VisitAsync(HttpClient client, Guid device, int seconds, string game = "orm")
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/visits")
            {
                Content = JsonContent.Create(new { visit = Guid.NewGuid(), device, seconds }),
            };
            req.Headers.Add("Origin", "https://stjaerspillet.dk"); req.Headers.Add("X-Stjaer-Spil", game);
            Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(req, Ct)).StatusCode);
        }
        var guest = factory.CreateBrowser();
        var device = Guid.NewGuid();
        await VisitAsync(guest, device, 60);
        await VisitAsync(guest, device, 60);
        await VisitAsync(admin, Guid.NewGuid(), 3600);
        await VisitAsync(guest, device, 10, "ukendt-spil");

        // 7 dage er standard, også når perioden i adressen er forkert.
        foreach (var url in new[] { "/admin/statistik", "/admin/statistik?dage=5000", "/admin/statistik?dage=30" })
        {
            var html = WebUtility.HtmlDecode(await admin.GetStringAsync(url, Ct));
            Assert.Contains("<strong>Der er åbnet et spil 4 gange</strong> og spillet i 1 t. 2 min. Det er 2 enheder på hjemmesiden. 1 af dem har været logget ind, og 1 har ikke.", html);
            Assert.Contains("<td data-label=\"Spil\">Ormen</td><td data-label=\"Spilletid\">1 t. 2 min.</td><td data-label=\"Starter\">3</td>"
                + "<td data-label=\"Enheder på hjemmesiden\">2</td><td data-label=\"Med login\">1</td><td data-label=\"Uden login\">1</td>", html);
            Assert.Contains("<td data-label=\"Spil\">ukendt-spil</td><td data-label=\"Spilletid\">10 sek.</td>", html);
            Assert.Contains("<td data-label=\"Mest spillet\">Ormen</td>", html);
            Assert.Matches("Ikke åbnet: [^<]*Bondegården", html);
        }
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();
}
