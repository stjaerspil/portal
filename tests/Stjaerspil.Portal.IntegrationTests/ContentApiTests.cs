using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Login;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Indholdslageret: gem, synlighed (godkendt + eget), grænser, spil-adskillelse, admin-SMS og sletning.</summary>
public partial class ContentApiTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    // Spillenes navne (de ligger på /spil/<navn>/ og kalder med portalens egen Origin og X-Stjaer-Spil).
    private const string Game = "bane";
    private const string OtherGame = "tegn";
    private const string Portal = "https://stjaerspillet.dk";
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 90000000;
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();

    // 1x1 PNG
    private const string Png = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    private async Task<HttpClient> PlayerAsync(string phone, bool nameShown = true)
    {
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        await client.PostFormAsync("/profil/ny", new Dictionary<string, string>
        {
            ["FirstName"] = "Spiller" + phone[^2..],
            ["Avatar"] = "fox",
            ["NameMayBeShown"] = nameShown ? "true" : "false",
        }, Ct);
        return client;
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, object? body = null, string origin = Game)
    {
        var req = new HttpRequestMessage(method, url);
        // En fuld adresse er en fremmed side; ellers er det et spils navn.
        if (origin.StartsWith("https://", StringComparison.Ordinal)) req.Headers.Add("Origin", origin);
        else AsGame(req, origin);
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    private static void AsGame(HttpRequestMessage req, string game)
    {
        req.Headers.Add("Origin", Portal);
        req.Headers.Add("X-Stjaer-Spil", game);
    }

    private async Task<JsonElement> SaveAsync(HttpClient client, string title = "Min bane", object? data = null, string? preview = Png, string origin = Game)
    {
        var res = await client.SendAsync(Request(HttpMethod.Post, "/api/v1/indhold",
            new { type = "bane", title, data = data ?? new { felter = new[] { 1, 2, 3 }, navn = "æøå" }, preview }, origin), Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private async Task<List<JsonElement>> ListAsync(HttpClient client, string origin = Game)
    {
        var res = await client.SendAsync(Request(HttpMethod.Get, "/api/v1/indhold?type=bane", origin: origin), Ct);
        res.EnsureSuccessStatusCode();
        return [.. (await res.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("items").EnumerateArray()];
    }

    private async Task SetStatusAsync(Guid id, Action<ContentItem> change)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        change(await db.ContentItems.SingleAsync(c => c.Id == id, Ct));
        await db.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task Saved_content_is_pending_and_only_visible_to_its_creator_until_approved()
    {
        var alice = await PlayerAsync(NewPhone());
        var bob = await PlayerAsync(NewPhone());
        var anonymous = factory.CreateBrowser();

        var saved = await SaveAsync(alice);
        var id = saved.GetProperty("id").GetGuid();
        Assert.Equal("pending", saved.GetProperty("status").GetString());
        Assert.True(saved.GetProperty("mine").GetBoolean());
        Assert.Equal("æøå", saved.GetProperty("data").GetProperty("navn").GetString());

        Assert.Contains(await ListAsync(alice), i => i.GetProperty("id").GetGuid() == id);
        Assert.DoesNotContain(await ListAsync(bob), i => i.GetProperty("id").GetGuid() == id);
        Assert.DoesNotContain(await ListAsync(anonymous), i => i.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.SendAsync(Request(HttpMethod.Get, $"/api/v1/indhold/{id}"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/v1/indhold/{id}/billede", Ct)).StatusCode);

        await SetStatusAsync(id, c => c.Approve(DateTimeOffset.UtcNow));

        var seen = (await ListAsync(bob)).Single(i => i.GetProperty("id").GetGuid() == id);
        Assert.False(seen.GetProperty("mine").GetBoolean());
        Assert.Equal("approved", seen.GetProperty("status").GetString());
        Assert.Equal("fox", seen.GetProperty("creator").GetProperty("avatar").GetString());
        Assert.Contains(await ListAsync(anonymous), i => i.GetProperty("id").GetGuid() == id);

        var full = await (await bob.SendAsync(Request(HttpMethod.Get, $"/api/v1/indhold/{id}"), Ct)).Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(3, full.GetProperty("data").GetProperty("felter").GetArrayLength());

        var image = await anonymous.GetAsync($"/api/v1/indhold/{id}/billede", Ct);
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Hidden_name_is_not_shown_to_others()
    {
        var shy = await PlayerAsync(NewPhone(), nameShown: false);
        var id = (await SaveAsync(shy)).GetProperty("id").GetGuid();
        await SetStatusAsync(id, c => c.Approve(DateTimeOffset.UtcNow));
        var other = await PlayerAsync(NewPhone());
        var seen = (await ListAsync(other)).Single(i => i.GetProperty("id").GetGuid() == id);
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("creator").GetProperty("name").ValueKind);
    }

    [Fact]
    public async Task Others_see_only_the_name_that_was_approved()
    {
        var alice = await PlayerAsync(NewPhone());
        var id = (await SaveAsync(alice)).GetProperty("id").GetGuid();
        await SetStatusAsync(id, c => c.Approve(DateTimeOffset.UtcNow, "Alice"));

        // Skaberen omdøber sig selv bagefter: andre ser stadig det godkendte navn, skaberen selv det nye.
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<PortalDbContext>().Profiles
                .Where(p => p.Id == scope.ServiceProvider.GetRequiredService<PortalDbContext>().ContentItems.Where(c => c.Id == id).Select(c => c.ProfileId).First())
                .ExecuteUpdateAsync(u => u.SetProperty(p => p.FirstName, "Grimt navn"), Ct);

        var other = await PlayerAsync(NewPhone());
        Assert.Equal("Alice", (await ListAsync(other)).Single(i => i.GetProperty("id").GetGuid() == id).GetProperty("creator").GetProperty("name").GetString());
        Assert.Equal("Grimt navn", (await ListAsync(alice)).Single(i => i.GetProperty("id").GetGuid() == id).GetProperty("creator").GetProperty("name").GetString());
    }

    [Fact]
    public async Task Games_only_see_their_own_content()
    {
        var alice = await PlayerAsync(NewPhone());
        var id = (await SaveAsync(alice)).GetProperty("id").GetGuid();
        await SetStatusAsync(id, c => c.Approve(DateTimeOffset.UtcNow));

        Assert.DoesNotContain(await ListAsync(alice, OtherGame), i => i.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.SendAsync(Request(HttpMethod.Get, $"/api/v1/indhold/{id}", origin: OtherGame), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.SendAsync(Request(HttpMethod.Delete, $"/api/v1/indhold/{id}", origin: OtherGame), Ct)).StatusCode);
    }

    [Fact]
    public async Task Games_on_the_portals_own_domain_are_named_by_header()
    {
        // Spil på /spil/<navn>/: same-origin, så GET har ingen Origin og POST har portalens egen. Navnet står i X-Stjaer-Spil.
        HttpRequestMessage SameOrigin(HttpMethod method, string url, string game, object? body = null)
        {
            var req = new HttpRequestMessage(method, url);
            req.Headers.Add("X-Stjaer-Spil", game);
            if (body is not null)
            {
                req.Headers.Add("Origin", "https://stjaerspillet.dk");
                req.Content = JsonContent.Create(body);
            }
            return req;
        }

        var alice = await PlayerAsync(NewPhone());
        var created = await alice.SendAsync(SameOrigin(HttpMethod.Post, "/api/v1/indhold", "sti-spil", new { type = "bane", title = "Sti", data = 1 }), Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();

        var mine = await alice.SendAsync(SameOrigin(HttpMethod.Get, "/api/v1/indhold?type=bane", "sti-spil"), Ct);
        Assert.Contains((await mine.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetGuid() == id);

        // Et andet spil ser det ikke, hverken under en anden sti eller på et gammelt subdomæne.
        Assert.Equal(HttpStatusCode.NotFound, (await alice.SendAsync(SameOrigin(HttpMethod.Get, $"/api/v1/indhold/{id}", "andet-spil"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.SendAsync(Request(HttpMethod.Get, $"/api/v1/indhold/{id}", origin: OtherGame), Ct)).StatusCode);
        // Ugyldigt navn er som intet navn.
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.SendAsync(SameOrigin(HttpMethod.Get, "/api/v1/indhold", "Ikke Et Navn"), Ct)).StatusCode);

        // Headeren hjælper ikke en fremmed side: ændringer kræver stadig portalens egen eller et spils Origin.
        var evil = new HttpRequestMessage(HttpMethod.Post, "/api/v1/indhold") { Content = JsonContent.Create(new { type = "bane", title = "x", data = 1 }) };
        evil.Headers.Add("Origin", "https://evil.dk");
        evil.Headers.Add("X-Stjaer-Spil", "sti-spil");
        Assert.Equal(HttpStatusCode.Forbidden, (await alice.SendAsync(evil, Ct)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await alice.SendAsync(SameOrigin(HttpMethod.Delete, $"/api/v1/indhold/{id}", "sti-spil", new { }), Ct)).StatusCode);
    }

    [Fact]
    public async Task Requests_without_a_game_origin_are_refused()
    {
        var alice = await PlayerAsync(NewPhone());
        var res = await alice.GetAsync("/api/v1/indhold", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);

        var post = await alice.SendAsync(Request(HttpMethod.Post, "/api/v1/indhold", new { type = "bane", title = "x", data = 1 }, "https://evil.dk"), Ct);
        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
    }

    [Fact]
    public async Task Form_posts_are_refused_even_from_a_game()
    {
        var alice = await PlayerAsync(NewPhone());
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/indhold")
        {
            Content = new StringContent("{\"type\":\"bane\",\"title\":\"x\",\"data\":1}", Encoding.UTF8, "text/plain"),
        };
        AsGame(req, Game);
        var res = await alice.SendAsync(req, Ct);
        Assert.Contains(res.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.UnsupportedMediaType });
        Assert.DoesNotContain(await ListAsync(alice), i => i.GetProperty("mine").GetBoolean());
    }

    [Fact]
    public async Task Must_be_logged_in_to_save()
    {
        var res = await factory.CreateBrowser().SendAsync(Request(HttpMethod.Post, "/api/v1/indhold", new { type = "bane", title = "x", data = 1 }), Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Theory]
    [InlineData("Bane", "x", "\"ok\"", null)]                // type med stort
    [InlineData("bane", "", "\"ok\"", null)]                 // tom titel
    [InlineData("bane", "x", "null", null)]                  // ingen data
    [InlineData("bane", "x", "\"ok\"", "data:image/gif;base64,R0lGODlhAQABAAAAACw=")]   // forkert billedtype
    [InlineData("bane", "x", "\"ok\"", "data:image/png;base64,aGVq")]                 // ikke en PNG
    public async Task Invalid_input_gives_danish_error(string type, string title, string dataJson, string? preview)
    {
        var alice = await PlayerAsync(NewPhone());
        var body = $"{{\"type\":{JsonSerializer.Serialize(type)},\"title\":{JsonSerializer.Serialize(title)},\"data\":{dataJson},\"preview\":{JsonSerializer.Serialize(preview)}}}";
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/indhold") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        AsGame(req, Game);
        var res = await alice.SendAsync(req, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.True((await res.Content.ReadFromJsonAsync<JsonElement>(Ct)).TryGetProperty("fejl", out _));
    }

    [Fact]
    public async Task Large_level_of_900_kb_with_150_kb_preview_is_saved_and_comes_back_unchanged()
    {
        var alice = await PlayerAsync(NewPhone());
        // En bane i stil med Tiled: mange tal i lag. ~900 KB som JSON-tekst.
        var layer = Enumerable.Range(0, 96 * 96).Select(i => i % 977).ToArray();
        var data = new { version = 1, navn = "æøå", lag = Enumerable.Range(0, 26).Select(_ => layer).ToArray() };
        var json = JsonSerializer.Serialize(data);
        Assert.InRange(Encoding.UTF8.GetByteCount(json), 850 * 1024, ContentItem.MaxDataBytes);
        var image = new byte[150 * 1024];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(image, 0);
        var preview = "data:image/png;base64," + Convert.ToBase64String(image);

        var saved = await SaveAsync(alice, "Stor bane", data, preview, origin: "aos");
        var id = saved.GetProperty("id").GetGuid();

        var res = await alice.SendAsync(Request(HttpMethod.Get, $"/api/v1/indhold/{id}", origin: "aos"), Ct);
        var full = await res.Content.ReadFromJsonAsync<JsonElement>(Ct);
        // Samme JSON-værdi (tegn som æøå må gerne komme tilbage uden \u-escape).
        using var sent = JsonDocument.Parse(json);
        Assert.True(JsonElement.DeepEquals(sent.RootElement, full.GetProperty("data")));
        Assert.Equal(image, await alice.GetByteArrayAsync($"/api/v1/indhold/{id}/billede", Ct));
    }

    [Fact]
    public void Save_endpoints_allow_a_body_of_one_and_a_half_megabyte()
    {
        var endpoints = factory.Services.GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>().Endpoints
            .OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/v1/indhold", StringComparison.Ordinal)
                        && e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()!.HttpMethods.Any(m => m is "POST" or "PUT"))
            .ToList();
        Assert.Equal(2, endpoints.Count);
        Assert.All(endpoints, e => Assert.Equal(1536 * 1024,
            e.Metadata.GetMetadata<Microsoft.AspNetCore.Http.Metadata.IRequestSizeLimitMetadata>()!.MaxRequestBodySize));
    }

    [Fact]
    public async Task Too_large_body_is_refused_before_it_is_read()
    {
        var alice = await PlayerAsync(NewPhone());
        var res = await alice.SendAsync(Request(HttpMethod.Post, "/api/v1/indhold",
            new { type = "bane", title = "Kæmpe", data = new string('a', 1600 * 1024) }), Ct);
        Assert.Contains(res.StatusCode, new[] { HttpStatusCode.RequestEntityTooLarge, HttpStatusCode.BadRequest });
        Assert.DoesNotContain(await ListAsync(alice), i => i.GetProperty("title").GetString() == "Kæmpe");
    }

    [Fact]
    public async Task Lone_surrogate_in_title_is_a_clean_error()
    {
        var alice = await PlayerAsync(NewPhone());
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/indhold")
        {
            Content = new StringContent("{\"type\":\"bane\",\"title\":\"a\\ud800\",\"data\":1}", Encoding.UTF8, "application/json"),
        };
        AsGame(req, Game);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.SendAsync(req, Ct)).StatusCode);
    }

    [Fact]
    public async Task Parallel_saves_cannot_exceed_the_daily_limit()
    {
        var alice = await PlayerAsync(NewPhone());
        var tasks = Enumerable.Range(0, 40).Select(i =>
            alice.SendAsync(Request(HttpMethod.Post, "/api/v1/indhold", new { type = "bane", title = $"N{i}", data = i }), Ct));
        var results = await Task.WhenAll(tasks);
        Assert.Equal(30, results.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(10, results.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task Creator_profile_id_is_not_shared_with_games()
    {
        var alice = await PlayerAsync(NewPhone());
        var saved = await SaveAsync(alice);
        await SetStatusAsync(saved.GetProperty("id").GetGuid(), c => c.Approve(DateTimeOffset.UtcNow));
        var bob = await PlayerAsync(NewPhone());
        var seen = (await ListAsync(bob)).First(i => i.GetProperty("id").GetGuid() == saved.GetProperty("id").GetGuid());
        Assert.False(seen.GetProperty("creator").TryGetProperty("profileId", out _));
    }

    [Fact]
    public async Task Too_large_data_is_refused()
    {
        var alice = await PlayerAsync(NewPhone());
        var res = await alice.SendAsync(Request(HttpMethod.Post, "/api/v1/indhold",
            new { type = "bane", title = "Stor", data = new string('a', ContentItem.MaxDataBytes + 10) }), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Creator_can_update_and_delete_but_others_cannot()
    {
        var alice = await PlayerAsync(NewPhone());
        var bob = await PlayerAsync(NewPhone());
        var id = (await SaveAsync(alice)).GetProperty("id").GetGuid();
        await SetStatusAsync(id, c => c.Approve(DateTimeOffset.UtcNow));

        var bobPut = await bob.SendAsync(Request(HttpMethod.Put, $"/api/v1/indhold/{id}", new { title = "Hacket", data = 1 }), Ct);
        Assert.Equal(HttpStatusCode.NotFound, bobPut.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.SendAsync(Request(HttpMethod.Delete, $"/api/v1/indhold/{id}"), Ct)).StatusCode);

        var put = await alice.SendAsync(Request(HttpMethod.Put, $"/api/v1/indhold/{id}", new { title = "Bedre bane", data = new { v = 2 } }), Ct);
        var updated = await put.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("pending", updated.GetProperty("status").GetString()); // skal godkendes igen
        Assert.Equal("Bedre bane", updated.GetProperty("title").GetString());
        Assert.DoesNotContain(await ListAsync(bob), i => i.GetProperty("id").GetGuid() == id);

        Assert.Equal(HttpStatusCode.NoContent, (await alice.SendAsync(Request(HttpMethod.Delete, $"/api/v1/indhold/{id}"), Ct)).StatusCode);
        Assert.DoesNotContain(await ListAsync(alice), i => i.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Admin_gets_at_most_one_sms_per_hour_about_pending_content()
    {
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<PortalDbContext>().SmsMessages.Where(m => m.Kind == SmsKind.AdminNotice).ExecuteDeleteAsync(Ct);
        var before = factory.Sms.Messages.Count(m => m.To == PortalFactory.AdminPhone && m.Text.Contains("venter på godkendelse"));

        var alice = await PlayerAsync(NewPhone());
        await SaveAsync(alice, "En");
        await SaveAsync(alice, "To");

        var notices = factory.Sms.Messages.Where(m => m.To == PortalFactory.AdminPhone && m.Text.Contains("venter på godkendelse")).ToList();
        Assert.Equal(before + 1, notices.Count);
        Assert.Contains("https://stjaerspillet.dk/admin", notices[^1].Text);

        factory.Clock.Advance(TimeSpan.FromMinutes(61));
        await SaveAsync(alice, "Tre");
        Assert.Equal(before + 2, factory.Sms.Messages.Count(m => m.To == PortalFactory.AdminPhone && m.Text.Contains("venter på godkendelse")));
    }

    [Fact]
    public async Task Parent_sees_and_withdraws_childs_content_on_min_side()
    {
        var phone = NewPhone();
        var parent = await PlayerAsync(phone);
        await parent.PostFormAsync("/profil/barn", new Dictionary<string, string> { ["FirstName"] = "Ida", ["Avatar"] = "unicorn" }, Ct);
        Guid idaId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            var acc = await db.Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct);
            idaId = (await db.Profiles.SingleAsync(p => p.AccountId == acc.Id && p.FirstName == "Ida", Ct)).Id;
        }
        await parent.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = idaId.ToString() }, Ct);
        var id = (await SaveAsync(parent, "Idas bane")).GetProperty("id").GetGuid();

        // Den voksne vælger sig selv igen, men ser stadig Idas bane (og billede) på Min side.
        await parent.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = (await OwnerIdAsync(phone)).ToString() }, Ct);
        await parent.PassAdultCheckAsync(Ct);
        var html = await parent.GetStringAsync("/min-side", Ct);
        Assert.Contains("Idas bane", html);
        Assert.Contains("Venter på godkendelse", html);
        Assert.Equal(HttpStatusCode.OK, (await parent.GetAsync($"/min-side?handler=Billede&id={id}", Ct)).StatusCode);
        // Via spil-API'et ser den voksne (som spiller) ikke barnets ikke-godkendte billede.
        Assert.Equal(HttpStatusCode.NotFound, (await parent.GetAsync($"/api/v1/indhold/{id}/billede", Ct)).StatusCode);

        var withdrawn = await parent.PostFormAsync("/min-side", new Dictionary<string, string>(), Ct, $"/min-side?handler=DeleteContent&id={id}");
        Assert.Equal("/min-side?besked=indhold-slettet", withdrawn.Headers.Location?.ToString());
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<PortalDbContext>().ContentItems.AnyAsync(c => c.Id == id, Ct));
    }

    [Fact]
    public async Task Other_accounts_cannot_withdraw_content_via_min_side()
    {
        var alice = await PlayerAsync(NewPhone());
        var id = (await SaveAsync(alice)).GetProperty("id").GetGuid();
        var bob = await PlayerAsync(NewPhone());
        await bob.PostFormAsync("/min-side", new Dictionary<string, string>(), Ct, $"/min-side?handler=DeleteContent&id={id}");
        await using var scope = factory.Services.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<PortalDbContext>().ContentItems.AnyAsync(c => c.Id == id, Ct));
    }

    [Fact]
    public async Task Account_deletion_keeps_approved_content_without_creator_and_removes_the_rest()
    {
        var phone = NewPhone();
        var alice = await PlayerAsync(phone);
        var approved = (await SaveAsync(alice, "Godkendt")).GetProperty("id").GetGuid();
        var pending = (await SaveAsync(alice, "Venter")).GetProperty("id").GetGuid();
        await SetStatusAsync(approved, c => c.Approve(DateTimeOffset.UtcNow));

        await alice.PostFormAsync("/slet?konto=1", new Dictionary<string, string>(), Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        await alice.PostFormAsync("/slet/kode", new Dictionary<string, string> { ["Target"] = "konto", ["Code"] = code }, Ct);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            var kept = await db.ContentItems.SingleAsync(c => c.Id == approved, Ct);
            Assert.Null(kept.ProfileId);
            Assert.Null(kept.AccountId);
            Assert.False(await db.ContentItems.AnyAsync(c => c.Id == pending, Ct));
        }

        var other = await PlayerAsync(NewPhone());
        var seen = (await ListAsync(other)).Single(i => i.GetProperty("id").GetGuid() == approved);
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("creator").ValueKind);
    }

    private async Task<Guid> OwnerIdAsync(string phone)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var acc = await db.Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct);
        return (await db.Profiles.SingleAsync(p => p.AccountId == acc.Id && p.IsOwner, Ct)).Id;
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();
}
