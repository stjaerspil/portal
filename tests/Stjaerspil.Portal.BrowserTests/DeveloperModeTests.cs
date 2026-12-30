using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Playwright;
using Stjaerspil.Portal.Web.Developer;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Portalen med en opdigtet kode til developer mode, ét udgivet spil og et ur, testen stiller.</summary>
public sealed class DeveloperModeFixture : BrowserFixture
{
    public const string Code = "0000";
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    protected override void ConfigurePortal(IWebHostBuilder builder)
    {
        builder.UseSetting("DeveloperMode:Code", Code);
        builder.UseSetting("FrontPage:Games:0:Place", "hallen");
        builder.UseSetting("FrontPage:Games:0:Name", "Udgivet");
        builder.UseSetting("FrontPage:Games:0:Url", "/spil/udgivet/");
        builder.ConfigureServices(s =>
        {
            s.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
            s.AddSingleton<IStartupFilter>(new GameHost());
        });
    }

    /// <summary>Tomme spil på /spil/ med de samme headers som spillenes egen vært (games: host/Games.Web/SecurityHeaders.cs).</summary>
    private sealed class GameHost : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Map("/spil", games => games.Run(http =>
            {
                var h = http.Response.Headers;
                h.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
                h["Cross-Origin-Opener-Policy"] = "same-origin";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";
                h.XContentTypeOptions = "nosniff";
                h.CacheControl = "no-cache";
                h.ContentType = "text/html; charset=utf-8";
                return http.Response.WriteAsync("<!doctype html><head><meta name=\"viewport\" content=\"width=device-width\"><script src=\"/sdk/stjaer.js\"></script></head>"
                    + "<body>Spil" + string.Concat(Enumerable.Repeat("<br>", 15)) + "<a href=\"/\" data-testid=\"home\">Til bykortet</a></body>");
            }));
            next(app);
        };
    }
}

/// <summary>Developer mode i en rigtig browser: koden, kortet, spillene og timen.</summary>
public class DeveloperModeTests(DeveloperModeFixture fx) : IClassFixture<DeveloperModeFixture>
{
    private static readonly string[] UnderDevelopment = [.. DeveloperGames.All.Select(g => g.Place)];

    /// <summary>En browser, der ikke ligner en test, så besøg ville tælle. Spillene er tomme sider med SDK'en (GameHost).</summary>
    private async Task<(IBrowserContext Context, IPage Page, List<string> Calls, List<string> Errors)> OpenAsync(string device = "iPad (gen 7)", bool webKit = false)
    {
        var context = await (webKit ? await fx.WebKitAsync() : fx.Browser).NewContextAsync(new(fx.Playwright.Devices[device]) { ReducedMotion = ReducedMotion.Reduce });
        await context.AddInitScriptAsync("Object.defineProperty(Navigator.prototype, 'webdriver', { get: () => false })");
        var (calls, errors) = (new List<string>(), new List<string>());
        context.Request += (_, r) =>
        {
            var path = new Uri(r.Url).AbsolutePath;
            if (path.StartsWith("/api/v1/", StringComparison.Ordinal) || path.StartsWith("/sdk/", StringComparison.Ordinal))
                lock (calls) calls.Add($"{r.Method} {path}");
        };
        var page = await context.NewPageAsync();
        page.PageError += (_, e) => errors.Add(e);
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED") && !m.Text.Contains("status of 40")) errors.Add(m.Text); };
        await page.GotoAsync(fx.BaseUrl + "/");
        await ReadyAsync(page);
        return (context, page, calls, errors);
    }

    private static Task ReadyAsync(IPage page) => BrowserFixture.MapReadyAsync(page);
    private static ILocator Off(IPage page) => page.GetByTestId("udvikler-fra");
    private static int Count(List<string> calls, string call) { lock (calls) return calls.Count(c => c == call); }
    private static Task<string[]> PlacesAsync(IPage page) => page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('#spil a[data-sted]')].map(a => a.dataset.sted)");

    private static async Task ExpectPlacesAsync(IPage page, string[] places) => Assert.Equal(places, await PlacesAsync(page));

    private static async Task OpenKeypadAsync(IPage page)
    {
        await page.Locator("#menu summary").TapAsync();
        await page.GetByTestId("udvikler").TapAsync();
        await Assertions.Expect(page.Locator("#udvikler")).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(550);   // de første tryk bliver slugt med vilje
    }

    private static async Task TypeAsync(IPage page, string code)
    {
        foreach (var digit in code) await page.Locator($"[data-ciffer='{digit}']").TapAsync();
    }

    private static async Task TurnOnAsync(IPage page)
    {
        await OpenKeypadAsync(page);
        await TypeAsync(page, DeveloperModeFixture.Code);
        await Assertions.Expect(Off(page)).ToBeVisibleAsync();
        await ReadyAsync(page);
        await Assertions.Expect(page.Locator(".udvikler-dug")).ToHaveCountAsync(0);
    }

    private static async Task TapAsync(IPage page, string place)
    {
        await page.EvaluateAsync("id => stjaerKort.seSted(id)", place);
        var p = await page.EvaluateAsync<float[]>("id => { const p = stjaerKort.punkt(id); return [p.x, p.y]; }", place);
        await page.Touchscreen.TapAsync(p[0], p[1]);
    }

    [Theory]
    [InlineData("iPhone 13")]
    [InlineData("iPhone 13 landscape")]
    [InlineData("iPad (gen 7)")]
    [InlineData("iPad (gen 7) landscape")]
    public async Task The_code_shows_every_game_and_off_hides_them_again(string device)
    {
        var (context, page, _, errors) = await OpenAsync(device);
        await using var _c = context;
        await ExpectPlacesAsync(page, ["hallen"]);

        await OpenKeypadAsync(page);
        foreach (var button in await page.Locator("#udvikler button").AllAsync())
        {
            var box = (await button.BoundingBoxAsync())!;
            Assert.True(box is { Width: >= 64, Height: >= 64 }, $"{box.Width}x{box.Height}");
            Assert.True(box.Y >= 0 && box.Y + box.Height <= page.ViewportSize!.Height, "Alle taster skal kunne ses uden at rulle");
        }
        await TypeAsync(page, "1111");
        await Assertions.Expect(page.Locator(".udvikler-besked")).ToHaveTextAsync("Forkert kode.");
        await ExpectPlacesAsync(page, ["hallen"]);
        await TypeAsync(page, DeveloperModeFixture.Code);
        await Assertions.Expect(Off(page)).ToBeVisibleAsync();
        await ReadyAsync(page);
        await ExpectPlacesAsync(page, ["hallen", .. UnderDevelopment]);
        Assert.Equal(fx.BaseUrl + "/", page.Url);
        await Assertions.Expect(page.Locator(".udvikler-dug")).ToHaveCountAsync(0);
        Assert.True((await Off(page).BoundingBoxAsync())!.Height >= 64);

        await Off(page).ClickAsync();
        await Assertions.Expect(Off(page)).ToHaveCountAsync(0);
        await ReadyAsync(page);
        await ExpectPlacesAsync(page, ["hallen"]);
        Assert.Null(await page.EvaluateAsync<string?>("() => sessionStorage.getItem('stjaer:udvikler')"));
        Assert.Empty(errors);
    }

    [Fact]
    public async Task A_game_under_development_opens_from_the_map_and_sends_no_statistics_or_points()
    {
        var (context, page, calls, errors) = await OpenAsync();
        await using var _c = context;
        await TurnOnAsync(page);

        await TapAsync(page, "moellen");
        await page.WaitForURLAsync("**/spil/eventyr/");
        await page.WaitForFunctionAsync("() => !!window.Stjaer");
        Assert.True(await page.EvaluateAsync<bool>("async () => await Stjaer.sendRunde({ level: 1, points: 5 }) === null"));
        Assert.Equal(401, await page.EvaluateAsync<int>("() => Stjaer.sendPoint(5).then(() => 0, e => e.status)"));
        Assert.Equal(0, Count(calls, "POST /api/v1/leaderboard"));

        // Et udgivet spil sender point som altid, men tæller heller ikke i statistikken fra denne fane.
        await page.GotoAsync(fx.BaseUrl + "/spil/udgivet/");
        await page.EvaluateAsync("() => Stjaer.sendPoint(5).catch(() => {})");
        await page.EvaluateAsync("() => Stjaer.sendRunde({ level: 1, points: 5 })");
        Assert.Equal(1, Count(calls, "POST /api/v1/leaderboard"));

        await page.GotoAsync(fx.BaseUrl + "/");
        await Assertions.Expect(Off(page)).ToBeVisibleAsync();
        Assert.Equal(0, Count(calls, "POST /api/v1/visits"));
        Assert.Equal(0, Count(calls, "POST /api/v1/rounds"));
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("iPhone 13")]
    [InlineData("iPad (gen 7)")]
    public async Task All_games_ends_with_the_games_under_development(string device)
    {
        var (context, page, _, errors) = await OpenAsync(device);
        await using var _c = context;
        await TurnOnAsync(page);

        await page.GotoAsync(fx.BaseUrl + "/alle-spil");
        var cards = page.GetByTestId("undervejs").GetByTestId("spilkort");
        foreach (var game in DeveloperGames.All) await Assertions.Expect(cards.Locator($".spilkort-spil[href='{game.Url}']")).ToHaveCountAsync(1);
        Assert.True(await page.EvaluateAsync<bool>("() => document.querySelector('[data-testid=alle-spil]').getBoundingClientRect().bottom <= document.querySelector('[data-testid=undervejs]').getBoundingClientRect().top"));
        Assert.True(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= innerWidth"));
        // Stjær Rundt kan ikke spilles endnu.
        await Assertions.Expect(cards.Last.GetByTestId("kommer-snart")).ToBeVisibleAsync();
        await Assertions.Expect(cards.Last.Locator("a[href]")).ToHaveCountAsync(0);

        var eventyr = page.Locator(".spilkort[data-url='/spil/eventyr/']");
        Assert.True((await eventyr.Locator(".spilkort-spil").BoundingBoxAsync())!.Height >= 64);
        await eventyr.Locator(".spilkort-prik").Nth(1).TapAsync();
        await Assertions.Expect(eventyr.Locator(".spilkort-prik").Nth(1)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("aktiv"));
        await ScreenshotAsync(page, device);

        await eventyr.Locator(".spilkort-spil").TapAsync();
        await page.WaitForURLAsync("**/spil/eventyr/");
        Assert.Empty(errors);

        // Er timen gået, er siden som for alle andre.
        fx.Clock.Advance(TimeSpan.FromMinutes(61));
        await page.GotoAsync(fx.BaseUrl + "/alle-spil", new() { WaitUntil = WaitUntilState.NetworkIdle });
        await Assertions.Expect(page.GetByTestId("undervejs")).ToHaveCountAsync(0);
    }

    private static async Task ScreenshotAsync(IPage page, string device)
    {
        if (Environment.GetEnvironmentVariable("SCREENSHOT_DIR") is not { Length: > 0 } dir) return;
        Directory.CreateDirectory(dir);
        await page.EvaluateAsync("() => document.querySelectorAll('img').forEach(i => i.loading = 'eager')");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"undervejs-{(device.StartsWith("iPad", StringComparison.Ordinal) ? "ipad" : "telefon")}.png"), FullPage = true });
    }

    [Fact]
    public async Task A_tab_without_developer_mode_is_as_before()
    {
        var (context, first, calls, _) = await OpenAsync();
        await using var _c = context;
        await TurnOnAsync(first);

        // En ny fane i samme browser er ikke i developer mode.
        lock (calls) calls.Clear();
        var page = await context.NewPageAsync();
        await page.GotoAsync(fx.BaseUrl + "/");
        await ReadyAsync(page);
        await ExpectPlacesAsync(page, ["hallen"]);
        await Assertions.Expect(Off(page)).ToHaveCountAsync(0);
        lock (calls) Assert.Empty(calls);

        // Og spillet tæller og sender som altid, uden at hente eller kalde noget nyt.
        await page.GotoAsync(fx.BaseUrl + "/spil/eventyr/");
        await page.Mouse.ClickAsync(50, 50);
        await page.EvaluateAsync("() => Stjaer.sendRunde({ level: 1, points: 5 })");
        await page.EvaluateAsync("() => Stjaer.sendPoint(5).catch(() => {})");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        lock (calls)
            Assert.Equal(["GET /sdk/stjaer.js", "POST /api/v1/leaderboard", "POST /api/v1/rounds", "POST /api/v1/visits"], calls.Order());
    }

    [Fact]
    public async Task Playing_keeps_it_on_and_an_idle_hour_ends_it_on_the_way_back()
    {
        var (context, page, calls, _) = await OpenAsync();
        await using var _c = context;
        await TurnOnAsync(page);

        for (var i = 0; i < 2; i++)
        {
            await page.GotoAsync(fx.BaseUrl + "/spil/eventyr/", new() { WaitUntil = WaitUntilState.NetworkIdle });
            fx.Clock.Advance(TimeSpan.FromMinutes(50));
            var reported = await page.RunAndWaitForResponseAsync(() => page.Mouse.ClickAsync(50, 50), "**/api/v1/developer/activity");
            Assert.Equal(204, reported.Status);
        }
        // Flere tryk i samme minut meldes ikke hver for sig.
        var before = Count(calls, "POST /api/v1/developer/activity");
        for (var i = 0; i < 5; i++) await page.Mouse.ClickAsync(50, 50);
        Assert.Equal(before, Count(calls, "POST /api/v1/developer/activity"));

        await page.GotoAsync(fx.BaseUrl + "/");
        await Assertions.Expect(Off(page)).ToBeVisibleAsync();

        await page.GotoAsync(fx.BaseUrl + "/spil/eventyr/", new() { WaitUntil = WaitUntilState.NetworkIdle });
        fx.Clock.Advance(TimeSpan.FromMinutes(61));
        await page.GotoAsync(fx.BaseUrl + "/");
        await ReadyAsync(page);
        await Assertions.Expect(Off(page)).ToHaveCountAsync(0);
        await ExpectPlacesAsync(page, ["hallen"]);
        Assert.Null(await page.EvaluateAsync<string?>("() => sessionStorage.getItem('stjaer:udvikler')"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task In_and_out_of_games_keeps_it_on_also_when_the_portal_restarts(bool webKit)
    {
        var (context, page, _, _) = await OpenAsync("iPhone 13", webKit);
        await using var _c = context;
        await TurnOnAsync(page);

        foreach (var restart in new[] { false, true })
        {
            await PlayAsync();
            await page.GetByTestId("home").TapAsync();
            await StillOnAsync();
            await PlayAsync();
            await page.GoBackAsync(new() { WaitUntil = WaitUntilState.Commit });
            await StillOnAsync();

            async Task PlayAsync()
            {
                await OpenEventyrAsync();
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                if (restart) await fx.RestartPortalAsync();
                var reported = await page.RunAndWaitForResponseAsync(() => page.Touchscreen.TapAsync(50, 50), "**/api/v1/developer/activity");
                Assert.Equal(204, reported.Status);
            }
        }

        // Playwrights WebKit på Ubuntu 26.04 henter af og til spillet, får svaret og bliver alligevel stående på kortet. Så trykkes der igen.
        // Kun når siden er hentet: åbner trykket ikke spillet, fejler testen som før.
        async Task OpenEventyrAsync()
        {
            for (var attempt = 1; ; attempt++)
            {
                var fetched = false;
                void OnRequest(object? _, IRequest r) => fetched |= r.IsNavigationRequest && r.Url.EndsWith("/spil/eventyr/", StringComparison.Ordinal);
                page.Request += OnRequest;
                try
                {
                    await TapAsync(page, "moellen");
                    await page.WaitForURLAsync("**/spil/eventyr/", new() { Timeout = webKit && attempt < 3 ? 10_000 : 30_000 });
                    return;
                }
                catch (TimeoutException) when (webKit && attempt < 3 && fetched && page.Url == fx.BaseUrl + "/") { }
                finally { page.Request -= OnRequest; }
            }
        }

        // Og den kan stadig slås fra.
        await Off(page).TapAsync();
        await Assertions.Expect(Off(page)).ToHaveCountAsync(0);
        await ReadyAsync(page);
        await ExpectPlacesAsync(page, ["hallen"]);

        async Task StillOnAsync()
        {
            await page.WaitForURLAsync(fx.BaseUrl + "/");
            await Assertions.Expect(Off(page)).ToBeVisibleAsync();
            await ReadyAsync(page);
            await ExpectPlacesAsync(page, ["hallen", .. UnderDevelopment]);
            await Assertions.Expect(page.Locator(".udvikler-dug")).ToHaveCountAsync(0);
        }
    }

    [Fact]
    public async Task After_an_idle_hour_on_the_map_the_first_tap_opens_nothing()
    {
        var (context, page, _, _) = await OpenAsync();
        await using var _c = context;
        await TurnOnAsync(page);
        await page.EvaluateAsync("id => stjaerKort.seSted(id)", "moellen");
        var p = await page.EvaluateAsync<float[]>("() => { const p = stjaerKort.punkt('moellen'); return [p.x, p.y]; }");
        // Som en iPad, der har sovet: ingen timere har kørt, men uret er gået.
        await page.EvaluateAsync("() => { const nu = Date.now; Date.now = () => nu() + 61 * 60000; }");

        await page.Touchscreen.TapAsync(p[0], p[1]);

        await Assertions.Expect(Off(page)).ToHaveCountAsync(0);
        await ReadyAsync(page);
        Assert.Equal(fx.BaseUrl + "/", page.Url);
        await ExpectPlacesAsync(page, ["hallen"]);
    }

    [Fact]
    public async Task Quick_extra_taps_hit_nothing_on_the_next_screen()
    {
        var (context, page, _, _) = await OpenAsync();
        await using var _c = context;

        // Menupunktet: det andet tryk lander på tastaturet.
        await page.Locator("#menu summary").ClickAsync();
        await page.EvaluateAsync("() => { document.querySelector('[data-udvikler-knap]').click(); document.querySelector('[data-ciffer=\"1\"]').click(); }");
        await Assertions.Expect(page.Locator("#udvikler")).ToBeVisibleAsync();
        Assert.Equal(0, await page.Locator(".udvikler-prikker .fyldt").CountAsync());

        // Luk: det næste tryk rammer laget og ikke kortet under det.
        await page.WaitForTimeoutAsync(550);
        var hit = await page.EvaluateAsync<string>("""
            () => new Promise(done => {
              document.getElementById('udvikler').addEventListener('close', () => done(document.elementFromPoint(innerWidth / 2, innerHeight / 2).className));
              document.querySelector('[data-testid="udvikler-luk"]').click();
            })
            """);
        Assert.Equal("udvikler-dug", hit);
        await Assertions.Expect(page.Locator(".udvikler-dug")).ToHaveCountAsync(0);
    }
}
