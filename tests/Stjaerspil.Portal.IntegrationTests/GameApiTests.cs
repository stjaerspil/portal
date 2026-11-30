using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Spil-API'et (/api/v1/mig), CORS for *.stjaerspillet.dk og "tilbage til spillet" efter login.</summary>
public partial class GameApiTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private const string Game = "https://test.stjaerspillet.dk";
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 70000000;
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();

    private async Task<(HttpClient Client, HttpResponseMessage Last)> SignInAsync(string phone, string? tilbage = null)
    {
        var client = factory.CreateBrowser();
        var q = tilbage is null ? "" : "?tilbage=" + Uri.EscapeDataString(tilbage);
        await client.PostFormAsync("/log-ind" + q, new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        var last = await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        return (client, last);
    }

    private Task<HttpResponseMessage> CreateOwnAsync(HttpClient client, string? query = null, bool showName = true) =>
        client.PostFormAsync("/profil/ny" + query, new Dictionary<string, string>
        {
            ["FirstName"] = "Martin",
            ["Avatar"] = "bear",
            ["NameMayBeShown"] = showName ? "true" : "false",
        }, Ct);

    private async Task<JsonElement> MeAsync(HttpClient client, string origin = Game)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/mig");
        req.Headers.Add("Origin", origin);
        var res = await client.SendAsync(req, Ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    [Fact]
    public async Task Anonymous_gets_logged_out_answer_with_login_link()
    {
        var me = await MeAsync(factory.CreateBrowser());
        Assert.False(me.GetProperty("loggedIn").GetBoolean());
        Assert.Equal(JsonValueKind.Null, me.GetProperty("player").ValueKind);
        Assert.Equal("https://stjaerspillet.dk/log-ind", me.GetProperty("links").GetProperty("login").GetString());
    }

    [Fact]
    public async Task Cors_allows_game_subdomain_with_credentials_and_never_caches()
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/mig");
        req.Headers.Add("Origin", Game);
        var res = await factory.CreateBrowser().SendAsync(req, Ct);

        Assert.Equal(Game, res.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", res.Headers.GetValues("Access-Control-Allow-Credentials").Single());
        Assert.Contains("no-store", res.Headers.CacheControl?.ToString());
    }

    [Theory]
    [InlineData("https://evil.dk")]
    [InlineData("http://test.stjaerspillet.dk")]
    [InlineData("https://www.stjaerspillet.dk")]
    public async Task Cors_ignores_other_origins(string origin)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/mig");
        req.Headers.Add("Origin", origin);
        var res = await factory.CreateBrowser().SendAsync(req, Ct);
        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Preflight_from_game_is_allowed()
    {
        using var req = new HttpRequestMessage(HttpMethod.Options, "/api/v1/mig");
        req.Headers.Add("Origin", Game);
        req.Headers.Add("Access-Control-Request-Method", "GET");
        req.Headers.Add("Access-Control-Request-Headers", "content-type");
        var res = await factory.CreateBrowser().SendAsync(req, Ct);
        Assert.True(res.IsSuccessStatusCode, res.StatusCode.ToString());
        Assert.Equal(Game, res.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Logged_in_game_sees_active_player_but_never_phone()
    {
        var phone = NewPhone();
        var (client, _) = await SignInAsync(phone);
        await CreateOwnAsync(client);

        var me = await MeAsync(client);
        Assert.True(me.GetProperty("loggedIn").GetBoolean());
        var player = me.GetProperty("player");
        Assert.Equal("bear", player.GetProperty("avatar").GetString());
        Assert.Equal("🐻", player.GetProperty("avatarEmoji").GetString());
        Assert.Equal("Martin", player.GetProperty("name").GetString());
        Assert.True(player.GetProperty("isAdult").GetBoolean());
        Assert.Empty(me.GetProperty("roles").EnumerateArray());
        var raw = me.GetRawText();
        Assert.DoesNotContain(phone, raw);
        Assert.DoesNotContain(phone[^2..] + "\"", raw);
    }

    [Fact]
    public async Task Child_name_is_hidden_unless_allowed_and_switching_player_changes_answer()
    {
        var phone = NewPhone();
        var (client, _) = await SignInAsync(phone);
        await CreateOwnAsync(client);
        await client.PostFormAsync("/profil/barn", new Dictionary<string, string>
        {
            ["FirstName"] = "Ida",
            ["Avatar"] = "unicorn",
        }, Ct);

        Guid idaId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            var acc = await db.Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct);
            idaId = (await db.Profiles.SingleAsync(p => p.FirstName == "Ida" && p.AccountId == acc.Id, Ct)).Id;
        }
        var chosen = await client.PostFormAsync("/profil/vaelg?tilbage=" + Uri.EscapeDataString(Game + "/bane"),
            new Dictionary<string, string> { ["profileId"] = idaId.ToString() }, Ct);
        Assert.Equal(Game + "/bane", chosen.Headers.Location?.ToString());

        var player = (await MeAsync(client)).GetProperty("player");
        Assert.Equal(idaId, player.GetProperty("id").GetGuid());
        Assert.Equal("unicorn", player.GetProperty("avatar").GetString());
        Assert.Equal(JsonValueKind.Null, player.GetProperty("name").ValueKind);
        Assert.False(player.GetProperty("isAdult").GetBoolean());
    }

    [Fact]
    public async Task Admin_role_only_while_the_adult_plays()
    {
        var phone = PortalFactory.AdminPhone[3..];
        var (client, _) = await SignInAsync(phone);
        await CreateOwnAsync(client);
        var me = await MeAsync(client);
        Assert.Contains("admin", me.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));

        await client.PostFormAsync("/profil/barn", new Dictionary<string, string> { ["FirstName"] = "Bo", ["Avatar"] = "dragon" }, Ct);
        Guid boId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            var acc = await db.Accounts.SingleAsync(a => a.Phone == PortalFactory.AdminPhone, Ct);
            boId = (await db.Profiles.FirstAsync(p => p.FirstName == "Bo" && p.AccountId == acc.Id, Ct)).Id;
        }
        await client.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = boId.ToString() }, Ct);
        Assert.Empty((await MeAsync(client)).GetProperty("roles").EnumerateArray());
    }

    [Fact]
    public async Task New_user_from_a_game_goes_through_profiles_and_back_to_the_game()
    {
        var target = Game + "/start?x=1";
        var (client, afterCode) = await SignInAsync(NewPhone(), target);
        var toNy = afterCode.Headers.Location!.ToString();
        Assert.StartsWith("/profil/ny?tilbage=", toNy);

        var afterOwn = await CreateOwnAsync(client, toNy["/profil/ny".Length..]);
        var toBarn = afterOwn.Headers.Location!.ToString();
        Assert.StartsWith("/profil/barn?foerste=1&tilbage=", toBarn);

        var barn = await client.GetStringAsync(toBarn, Ct);
        Assert.Contains($"href=\"{target.Replace("&", "&amp;")}\"", barn); // "Spring over" går tilbage til spillet
    }

    [Fact]
    public async Task New_code_link_keeps_the_way_back_to_the_game()
    {
        var phone = NewPhone();
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind?tilbage=" + Uri.EscapeDataString(Game + "/"), new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var html = await client.GetStringAsync("/log-ind/kode", Ct);
        Assert.Contains("href=\"/log-ind?tilbage=https%3A%2F%2Ftest.stjaerspillet.dk%2F\"", html);
    }

    [Fact]
    public async Task Non_ascii_return_path_is_encoded_in_the_redirect()
    {
        var phone = NewPhone();
        var (first, _) = await SignInAsync(phone);
        await CreateOwnAsync(first);
        var (_, afterCode) = await SignInAsync(phone, "/æ");
        Assert.Equal("/%C3%A6", afterCode.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Existing_user_is_sent_back_to_the_game_after_login()
    {
        var phone = NewPhone();
        var (first, _) = await SignInAsync(phone);
        await CreateOwnAsync(first);

        var (_, afterCode) = await SignInAsync(phone, Game + "/");
        Assert.Equal(Game + "/", afterCode.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("https://evil.dk/")]
    [InlineData("//evil.dk")]
    public async Task Foreign_return_urls_are_ignored(string tilbage)
    {
        var phone = NewPhone();
        var (first, _) = await SignInAsync(phone);
        await CreateOwnAsync(first);

        var (client, afterCode) = await SignInAsync(phone, tilbage);
        Assert.Equal("/", afterCode.Headers.Location?.ToString());

        var res = await client.GetAsync("/log-ind?tilbage=" + Uri.EscapeDataString(tilbage), Ct);
        Assert.Equal("/", res.Headers.Location?.ToString());
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex CodeRegex();
}
