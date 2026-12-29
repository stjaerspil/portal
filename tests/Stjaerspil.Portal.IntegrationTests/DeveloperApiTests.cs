using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Web.Developer;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Developer mode over HTTP (/api/v1/developer og forsiden).</summary>
public class DeveloperApiTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    // Opdigtet: den rigtige kode står kun i serverens miljø.
    private const string Code = "0000";
    private const string Wrong = "1111";
    private const string Url = "/api/v1/developer";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Ny portal pr. test, så forkerte koder ikke smitter. <paramref name="proxy"/>: adressen, forbindelsen kommer fra.</summary>
    private HttpClient Client(string? code = Code, string? proxy = null) => factory.WithWebHostBuilder(b =>
    {
        if (code is not null) b.UseSetting("DeveloperMode:Code", code);
        b.UseSetting("FrontPage:Games:0:Place", "vulkanen");
        b.UseSetting("FrontPage:Games:0:Name", "Udgivet");
        b.UseSetting("FrontPage:Games:0:Url", "/spil/bank-paa/");
        if (proxy is not null) b.ConfigureServices(s => s.AddSingleton<IStartupFilter>(new ConnectionFrom(IPAddress.Parse(proxy))));
    }).CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://stjaerspillet.dk") });

    private async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, string? key = null, object? body = null,
        string? forwardedFor = null, string? origin = "https://stjaerspillet.dk")
    {
        var req = new HttpRequestMessage(method, url);
        if (origin is not null) req.Headers.Add("Origin", origin);
        if (key is not null) req.Headers.Add("X-Stjaer-Udvikler", key);
        if (forwardedFor is not null) req.Headers.Add("X-Forwarded-For", forwardedFor);
        if (body is not null) req.Content = JsonContent.Create(body);
        return await client.SendAsync(req, Ct);
    }

    private Task<HttpResponseMessage> StartAsync(HttpClient client, string code, string? forwardedFor = null) =>
        SendAsync(client, HttpMethod.Post, Url, body: new { code }, forwardedFor: forwardedFor);

    private async Task<string> KeyAsync(HttpClient client)
    {
        var res = await StartAsync(client, Code);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("key").GetString()!;
    }

    [Fact]
    public async Task Without_a_code_neither_button_nor_api_exists()
    {
        var client = Client(code: null);

        var html = await client.GetStringAsync("/", Ct);
        Assert.DoesNotContain("udvikler", html);
        Assert.DoesNotContain("Developer", html);
        Assert.Equal(HttpStatusCode.NotFound, (await StartAsync(client, Code)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(client, HttpMethod.Get, Url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(client, HttpMethod.Post, Url + "/activity")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(client, HttpMethod.Delete, Url)).StatusCode);
    }

    [Fact]
    public async Task The_front_page_has_the_button_but_says_nothing_about_the_games()
    {
        var client = Client();

        var html = await client.GetStringAsync("/", Ct);
        Assert.Contains("data-udvikler-knap", html);
        foreach (var game in DeveloperGames.All.Where(g => g.Place != "vulkanen"))
        {
            Assert.DoesNotContain(game.Name, html);
            Assert.DoesNotContain(game.Url, html);
        }
        // Knappen hører til kortet.
        Assert.DoesNotContain("data-udvikler-knap", await client.GetStringAsync("/privatliv", Ct));
        var refused = await SendAsync(client, HttpMethod.Get, Url);
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.DoesNotContain("/spil/", await refused.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task The_code_gives_the_games_that_are_not_on_the_map()
    {
        var client = Client();
        var res = await SendAsync(client, HttpMethod.Get, Url, await KeyAsync(client));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.True(res.Headers.CacheControl!.NoStore);
        var games = (await res.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("games").EnumerateArray().Select(g => g.GetProperty("place").GetString());
        Assert.Equal(["tivoli", "minen", "moellen", "engsoeen", "oeen"], games);   // Bank på! er udgivet i denne test
    }

    [Fact]
    public async Task The_server_ends_it_an_hour_after_the_last_activity()
    {
        var client = Client();
        var key = await KeyAsync(client);

        factory.Clock.Advance(TimeSpan.FromMinutes(59));
        var active = await SendAsync(client, HttpMethod.Post, Url + "/activity", key);
        Assert.Equal(HttpStatusCode.NoContent, active.StatusCode);
        key = Renewed(active);
        factory.Clock.Advance(TimeSpan.FromMinutes(59));
        var games = await SendAsync(client, HttpMethod.Get, Url, key);
        Assert.Equal(HttpStatusCode.OK, games.StatusCode);
        key = Renewed(games);
        factory.Clock.Advance(TimeSpan.FromMinutes(61));
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(client, HttpMethod.Post, Url + "/activity", key)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(client, HttpMethod.Get, Url, key)).StatusCode);
    }

    private static string Renewed(HttpResponseMessage res) => Assert.Single(res.Headers.GetValues("X-Stjaer-Udvikler"));

    [Fact]
    public async Task A_restart_keeps_the_key_and_a_new_code_ends_it()
    {
        var key = await KeyAsync(Client());

        // Hver Client() er en ny portal på den samme database, som efter en udgivelse.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(Client(), HttpMethod.Get, Url, key)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(Client(code: "2222"), HttpMethod.Get, Url, key)).StatusCode);
    }

    [Fact]
    public async Task Turning_it_off_ends_the_key()
    {
        var client = Client();
        var key = await KeyAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, HttpMethod.Delete, Url, key)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(client, HttpMethod.Get, Url, key)).StatusCode);
    }

    [Fact]
    public async Task Another_site_cannot_try_codes()
    {
        var client = Client();
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Post, Url, body: new { code = Code }, origin: "https://evil.example")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Post, Url, body: new { code = Code }, origin: null)).StatusCode);
    }

    [Fact]
    public async Task The_pause_follows_the_client_and_not_the_proxy()
    {
        // Som i Coolify: alle forbindelser kommer fra proxyen på et privat net, og den sætter klientens adresse som sidste led.
        var client = Client(proxy: "10.0.1.5");
        for (var i = 1; i < DeveloperMode.MaxWrongPerIp; i++)
            Assert.Equal(HttpStatusCode.Forbidden, (await StartAsync(client, Wrong, "203.0.113.7")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await StartAsync(client, Wrong, "203.0.113.7")).StatusCode);

        // Klienten kan ikke slippe for pausen ved selv at skrive en adresse i headeren.
        Assert.Equal(HttpStatusCode.TooManyRequests, (await StartAsync(client, Code, "198.51.100.1, 203.0.113.7")).StatusCode);
        // En anden klient bag samme proxy mærker den ikke.
        Assert.Equal(HttpStatusCode.OK, (await StartAsync(client, Code, "203.0.113.8")).StatusCode);

        factory.Clock.Advance(DeveloperMode.Pause);
        Assert.Equal(HttpStatusCode.OK, (await StartAsync(client, Code, "203.0.113.7")).StatusCode);
    }

    [Theory]
    [InlineData("/sdk/stjaer.js")]
    [InlineData("/sdk/udvikler.js")]
    public async Task The_browser_asks_for_a_new_sdk_each_time(string path)
    {
        // Ellers kunne en gammel udgave i browseren tælle med i statistikken, selv om fanen er i developer mode.
        var res = await Client().GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.True(res.Headers.CacheControl!.NoCache);
    }

    private sealed class ConnectionFrom(IPAddress address) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((http, rest) =>
            {
                http.Connection.RemoteIpAddress = address;
                return rest(http);
            });
            next(app);
        };
    }
}
