using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>
/// Fælles login: et spil under /spil/&lt;navn&gt;/ bruger portalens login og ser den valgte spiller.
/// Spillet er det rigtige testspil fra games/test (se <see cref="TestspilFixture"/>).
/// </summary>
public partial class GameLoginTests(TestspilFixture fx) : IClassFixture<TestspilFixture>
{
    public static TheoryData<string, string> Devices => new()
    {
        { "iPhone 13", "42000001" },
        { "iPad (gen 7)", "42000002" },
    };

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Game_uses_portal_login_and_shows_chosen_player(string device, string phone)
    {
        await using var context = await fx.Browser.NewContextAsync(fx.Playwright.Devices[device]);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        // ERR_NETWORK_CHANGED kommer fra CI-maskinen, når Docker ændrer netværket under testen (som i AlleSpilTests).
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED")) errors.Add(m.Text); };

        // 1. Ikke logget ind: spillet viser "Log ind".
        await OpenGameAsync(page);
        await Assertions.Expect(page.Locator("#status")).ToHaveTextAsync("Du er ikke logget ind.", new() { Timeout = 15_000 });
        await page.GetByRole(AriaRole.Button, new() { Name = "Log ind" }).ClickAsync();

        // 2. Login på portalen, ny voksen + et barn.
        await page.WaitForURLAsync(fx.PortalUrl + "/log-ind?**", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByLabel("Mobilnummer").FillAsync(phone);
        await page.GetByRole(AriaRole.Button, new() { Name = "Send kode" }).ClickAsync();
        await page.WaitForURLAsync("**/log-ind/kode", new() { WaitUntil = WaitUntilState.Commit });
        var code = CodeRegex().Match(fx.Sms.LastTo("+45" + phone)!.Text).Value;
        await page.GetByLabel("Kode fra SMS").FillAsync(code);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log ind" }).ClickAsync();

        await page.WaitForURLAsync("**/profil/ny?**", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByLabel("Dit fornavn eller kaldenavn").FillAsync("Martin");
        await page.GetByRole(AriaRole.Radio, new() { Name = "Bjørn" }).CheckAsync();
        await page.GetByLabel("Mit navn må vises for andre spillere").CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Gem min profil" }).ClickAsync();

        await page.WaitForURLAsync("**/profil/barn?**", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByLabel("Barnets fornavn eller kaldenavn").FillAsync("Ida");
        await page.GetByRole(AriaRole.Radio, new() { Name = "Enhjørning" }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Gem barnet" }).ClickAsync();

        // 3. Vælg Ida, og så tilbage i spillet, som viser Ida's figur (navnet må ikke vises).
        await page.WaitForURLAsync("**/profil/vaelg?**", new() { WaitUntil = WaitUntilState.Commit });
        await page.GetByRole(AriaRole.Button, new() { Name = "Ida, Enhjørning" }).ClickAsync();
        await page.WaitForURLAsync(fx.GameUrl, new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.Locator("#status")).ToHaveTextAsync("Et barn spiller.");
        await Assertions.Expect(page.Locator("#avatar")).ToHaveTextAsync("🦄");
        await Assertions.Expect(page.Locator("#name")).ToHaveTextAsync("Enhjørning");

        // Gem en stjerne i portalens indholdslager: den venter på godkendelse og ses kun af Ida selv.
        await page.GetByRole(AriaRole.Button, new() { Name = "Gem stjernen" }).ClickAsync();
        await Assertions.Expect(page.Locator("#saved")).ToHaveTextAsync("Gemt! Den venter på godkendelse.");
        // Kun barnets egen stjerne venter (godkendte stjerner fra admin-testen kan også stå på listen).
        await Assertions.Expect(page.GetByTestId("star").Filter(new() { HasText = "Venter" })).ToHaveCountAsync(1);
        await ScreenshotAsync(page, device, "spil-barn");

        // 4. Skift spiller fra spillet: til den voksne, og tilbage igen.
        await page.GetByRole(AriaRole.Button, new() { Name = "Skift spiller" }).ClickAsync();
        await page.WaitForURLAsync("**/profil/vaelg?**", new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Tilbage til spillet" })).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Martin, Bjørn, voksen" }).ClickAsync();

        // Fra barn til voksen: voksen-spørgsmål (regnestykke) først.
        await page.WaitForURLAsync("**/profil/voksen?**", new() { WaitUntil = WaitUntilState.Commit });
        var question = await page.Locator("label[for=answer]").TextContentAsync();
        var numbers = Regex.Matches(question!, "[0-9]+").Select(m => int.Parse(m.Value)).ToArray();
        await AssertNoHorizontalScrollAsync(page);
        await ScreenshotAsync(page, device, "voksen-spoergsmaal");
        await page.GetByLabel(question!).FillAsync((numbers[0] * numbers[1]).ToString());
        await page.GetByRole(AriaRole.Button, new() { Name = "Fortsæt" }).ClickAsync();
        await page.WaitForURLAsync(fx.GameUrl, new() { WaitUntil = WaitUntilState.Commit });
        await Assertions.Expect(page.Locator("#name")).ToHaveTextAsync("Martin");
        await Assertions.Expect(page.Locator("#status")).ToHaveTextAsync("Den voksne spiller.");

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("/spil/ormen/", "<meta name=\"stjaer-spil\" content=\"orm\">", "orm")]
    [InlineData("/spil/mini/fiskeren/", "<meta name=\"stjaer-spil\" content=\"soeen\">", "soeen")]
    [InlineData("/spil/orm/", "", "orm")]
    [InlineData("/spil/orm/", "<meta name=\"stjaer-spil\" content=\"Ugyldigt navn\">", "orm")]
    public async Task Game_keeps_its_name_when_the_url_changes(string path, string meta, string expected)
    {
        await using var context = await fx.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.RouteAsync("**" + path, r => r.FulfillAsync(new()
        {
            ContentType = "text/html; charset=utf-8",
            Body = $"<!doctype html><head>{meta}<script src=\"/sdk/stjaer.js\"></script></head>",
        }));
        string? header = null;
        await page.RouteAsync("**/api/v1/mig", async r =>
        {
            header = r.Request.Headers.GetValueOrDefault("x-stjaer-spil");
            await r.FulfillAsync(new() { ContentType = "application/json", Body = "{}" });
        });

        await OpenWithSdkAsync(page, fx.PortalUrl + path);

        Assert.Equal(expected, await page.EvaluateAsync<string>("() => Stjaer.spil"));
        await page.EvaluateAsync("() => Stjaer.mig()");
        Assert.Equal(expected, header);
    }

    [Theory]
    [InlineData("Stjaer.hentGemt('a'")]
    [InlineData("Stjaer.gemGemt('a', 1, 0")]
    [InlineData("Stjaer.gemVindue(1, null")]
    [InlineData("Stjaer.sendHilsen('b', 'hjerte'")]
    [InlineData("Stjaer.hentHilsner('c'")]
    public async Task Game_can_say_whose_things_it_sends(string call)
    {
        await using var context = await fx.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.RouteAsync("**/spil/gaarden/", r => r.FulfillAsync(new()
        {
            ContentType = "text/html; charset=utf-8",
            Body = "<!doctype html><head><meta name=\"stjaer-spil\" content=\"gaard\"><script src=\"/sdk/stjaer.js\"></script></head>",
        }));
        var sent = new List<string?>();
        await page.RouteAsync(new Regex("/api/v1/(gemt|vindue|hilsner)"), async r =>
        {
            Assert.Equal("gaard", r.Request.Headers["x-stjaer-spil"]);
            if (r.Request.Method != "GET") Assert.Equal("application/json", r.Request.Headers["content-type"]);
            sent.Add(r.Request.Headers.GetValueOrDefault("x-stjaer-spiller"));
            await r.FulfillAsync(new() { ContentType = "application/json", Body = "{}" });
        });
        await OpenWithSdkAsync(page, fx.PortalUrl + "/spil/gaarden/");

        // Ældre spil siger ikke, hvem det er til. Så gælder den valgte spiller, som før.
        await page.EvaluateAsync($"() => {call})");
        await page.EvaluateAsync($"() => {call}, 'barnets-id')");
        Assert.Equal([null, "barnets-id"], sent);
    }

    [Fact]
    public async Task Game_reports_its_visit_and_time_without_doing_anything()
    {
        await using var context = await fx.Browser.NewContextAsync(new() { UserAgent = "Mozilla/5.0 (Macintosh) Safari/605.1.15" });
        var page = await context.NewPageAsync();
        // Tests tælles ikke, så her ligner browseren en almindelig. Uret styres, så der ikke skal ventes.
        await page.AddInitScriptAsync("Object.defineProperty(Navigator.prototype, 'webdriver', { get: () => false })");
        await page.Clock.InstallAsync();
        await page.RouteAsync("**/spil/ormen/", r => r.FulfillAsync(new()
        {
            ContentType = "text/html; charset=utf-8",
            Body = "<!doctype html><head><meta name=\"stjaer-spil\" content=\"orm\"><script src=\"/sdk/stjaer.js\"></script></head>",
        }));
        var first = await page.RunAndWaitForResponseAsync(() => OpenWithSdkAsync(page, fx.PortalUrl + "/spil/ormen/"), "**/api/v1/visits");
        Assert.Equal(204, first.Status);
        Assert.Equal("orm", first.Request.Headers["x-stjaer-spil"]);
        var start = first.Request.PostDataJSON()!.Value;
        Assert.Equal(0, start.GetProperty("seconds").GetInt32());

        var next = await page.RunAndWaitForResponseAsync(() => page.Clock.RunForAsync(61_000), "**/api/v1/visits");
        Assert.Equal(204, next.Status);
        var later = next.Request.PostDataJSON()!.Value;
        Assert.InRange(later.GetProperty("seconds").GetInt32(), 60, 65);
        Assert.Equal(start.GetProperty("visit").GetString(), later.GetProperty("visit").GetString());
        Assert.Equal(start.GetProperty("device").GetString(), later.GetProperty("device").GetString());
    }

    [Fact]
    public async Task Automated_browsers_are_not_counted()
    {
        await using var context = await fx.Browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.RouteAsync("**/spil/ormen/", r => r.FulfillAsync(new()
        {
            ContentType = "text/html; charset=utf-8",
            Body = "<!doctype html><head><script src=\"/sdk/stjaer.js\"></script></head>",
        }));
        var calls = 0;
        page.Request += (_, r) => { if (IsStatistics(r.Url)) calls++; };
        await OpenWithSdkAsync(page, fx.PortalUrl + "/spil/ormen/", WaitUntilState.NetworkIdle);
        Assert.Equal("ormen", await page.EvaluateAsync<string>("() => Stjaer.spil"));
        // Spillet får samme svar som ellers, så det ikke prøver igen.
        Assert.True(await page.EvaluateAsync<bool>("async () => await Stjaer.sendRunde({ level: 1, points: 5 }) === null"));
        Assert.Equal(0, calls);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (iPad; CPU OS 18_3 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.3 Mobile/15E148 Safari/604.1", true)]
    [InlineData("Mozilla/5.0 (Linux; Android 11; CUBOT X50) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Mobile Safari/537.36", true)]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; Googlebot/2.1; +http://www.google.com/bot.html) Chrome/130.0.0.0 Safari/537.36", false)]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/130.0.0.0 Safari/537.36", false)]
    public async Task Only_real_browsers_are_counted(string userAgent, bool counted)
    {
        await using var context = await fx.Browser.NewContextAsync(new() { UserAgent = userAgent });
        Assert.Equal(counted ? 2 : 0, await StatisticsCallsAsync(context, ""));
    }

    [Fact]
    public async Task A_browser_can_be_left_out_of_the_statistics_and_counted_again()
    {
        await using var context = await fx.Browser.NewContextAsync(new() { UserAgent = "Mozilla/5.0 (Macintosh) Safari/605.1.15" });
        Assert.Equal(2, await StatisticsCallsAsync(context, "?tael=nejtak"));
        Assert.Equal(0, await StatisticsCallsAsync(context, "?x=1&tael=nej"));
        Assert.Equal(0, await StatisticsCallsAsync(context, ""));
        Assert.Equal(2, await StatisticsCallsAsync(context, "?tael=ja"));
        Assert.Equal(2, await StatisticsCallsAsync(context, ""));
    }

    private static bool IsStatistics(string url) =>
        url.EndsWith("/api/v1/visits", StringComparison.Ordinal) || url.EndsWith("/api/v1/rounds", StringComparison.Ordinal);

    /// <summary>Åbner et spil i en browser, der ikke ligner en test, sender en runde og tæller kaldene: besøget og runden er 2.</summary>
    private async Task<int> StatisticsCallsAsync(IBrowserContext context, string query)
    {
        var page = await context.NewPageAsync();
        await page.AddInitScriptAsync("Object.defineProperty(Navigator.prototype, 'webdriver', { get: () => false })");
        await page.RouteAsync("**/spil/ormen/**", r => r.FulfillAsync(new()
        {
            ContentType = "text/html; charset=utf-8",
            Body = "<!doctype html><head><script src=\"/sdk/stjaer.js\"></script></head>",
        }));
        var calls = 0;
        await page.RouteAsync("**/api/v1/**", r =>
        {
            if (IsStatistics(r.Request.Url)) calls++;
            return r.FulfillAsync(new() { Status = 204 });
        });
        await OpenWithSdkAsync(page, fx.PortalUrl + "/spil/ormen/" + query, WaitUntilState.NetworkIdle);
        await page.EvaluateAsync("() => Stjaer.sendRunde({ level: 1, points: 5 })");
        // Lukkes siden med det samme, melder besøget sin tid en gang til, og det skal ikke tælles her.
        var seen = calls;
        await page.CloseAsync();
        return seen;
    }

    public static TheoryData<string, string> AdminDevices => new()
    {
        { "iPhone 13", "42000011" },
        { "iPad (gen 7)", "42000012" },
    };

    [Theory]
    [MemberData(nameof(AdminDevices))]
    public async Task Admin_approves_a_star_and_the_game_shows_it_approved(string device, string phone)
    {
        // Et barn gemmer en stjerne i spillet.
        await using var kid = await fx.Browser.NewContextAsync(fx.Playwright.Devices[device]);
        var game = await kid.NewPageAsync();
        await game.GotoAsync(fx.PortalUrl + "/log-ind");
        await SignInAsync(game, phone);
        await game.WaitForURLAsync("**/profil/ny", new() { WaitUntil = WaitUntilState.Commit });
        await game.GetByLabel("Dit fornavn eller kaldenavn").FillAsync("Far");
        await game.GetByRole(AriaRole.Radio, new() { Name = "Bjørn" }).CheckAsync();
        await game.GetByRole(AriaRole.Button, new() { Name = "Gem min profil" }).ClickAsync();
        await game.WaitForURLAsync("**/profil/barn?**", new() { WaitUntil = WaitUntilState.Commit });
        await game.GetByLabel("Barnets fornavn eller kaldenavn").FillAsync("Bo");
        await game.GetByRole(AriaRole.Radio, new() { Name = "Ræv" }).CheckAsync();
        await game.GetByRole(AriaRole.Button, new() { Name = "Gem barnet" }).ClickAsync();
        await game.WaitForURLAsync("**/profil/vaelg", new() { WaitUntil = WaitUntilState.Commit });
        await game.GetByRole(AriaRole.Button, new() { Name = "Bo, Ræv" }).ClickAsync();
        await game.WaitForURLAsync(fx.PortalUrl + "/", new() { WaitUntil = WaitUntilState.Commit });
        await OpenGameAsync(game);
        await game.GetByRole(AriaRole.Button, new() { Name = "Gem stjernen" }).ClickAsync();
        var pending = game.GetByTestId("star").Filter(new() { HasText = "Venter" });
        await Assertions.Expect(pending).ToHaveCountAsync(1);
        var approvedBefore = await game.GetByTestId("star").Filter(new() { HasText = "Godkendt" }).CountAsync();

        // Admin godkender den på /admin.
        await using var adminContext = await fx.Browser.NewContextAsync(fx.Playwright.Devices[device]);
        var admin = await adminContext.NewPageAsync();
        var errors = new List<string>();
        admin.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED")) errors.Add(m.Text); };
        await admin.GotoAsync(fx.PortalUrl + "/log-ind?tilbage=%2Fadmin");
        await SignInAsync(admin, TestspilFixture.AdminPhone);
        await admin.WaitForURLAsync(new Regex("/admin$|/profil/ny"), new() { WaitUntil = WaitUntilState.Commit });
        if (admin.Url.Contains("/profil/ny"))
        {
            await admin.GetByLabel("Dit fornavn eller kaldenavn").FillAsync("Admin");
            await admin.GetByRole(AriaRole.Radio, new() { Name = "Ugle" }).CheckAsync();
            await admin.GetByRole(AriaRole.Button, new() { Name = "Gem min profil" }).ClickAsync();
            await admin.WaitForURLAsync("**/profil/barn?**", new() { WaitUntil = WaitUntilState.Commit });
            await admin.GotoAsync(fx.PortalUrl + "/admin");
        }

        var item = admin.GetByTestId("queue-item").Filter(new() { HasText = "Bo" });
        await Assertions.Expect(item).ToHaveCountAsync(1);
        await Assertions.Expect(item.Locator("img.admin-preview")).ToBeVisibleAsync();
        Assert.True(await item.Locator("img.admin-preview").EvaluateAsync<bool>("i => i.complete && i.naturalWidth > 0"), "Billedet vises ikke");
        await AssertNoHorizontalScrollAsync(admin);
        await ScreenshotAsync(admin, device, "admin-koe");
        await item.GetByRole(AriaRole.Button, new() { Name = "Godkend Stjerne" }).ClickAsync();
        await Assertions.Expect(admin.GetByTestId("notice")).ToHaveTextAsync("Godkendt.");

        foreach (var path in new[] { "/admin/brugere", "/admin/sms" })
        {
            await admin.GotoAsync(fx.PortalUrl + path);
            await AssertNoHorizontalScrollAsync(admin);
            await ScreenshotAsync(admin, device, "admin-" + path.Split('/')[^1]);
        }
        Assert.Empty(errors);

        // Spillet viser nu stjernen som godkendt.
        await game.ReloadAsync();
        await Assertions.Expect(game.GetByTestId("star").Filter(new() { HasText = "Godkendt" })).ToHaveCountAsync(approvedBefore + 1);
        await Assertions.Expect(pending).ToHaveCountAsync(0);
    }

    /// <summary>
    /// Åbner spillet. Starter en anden testklasse en container imens, skifter CI-maskinens netværk, og Chromium afbryder
    /// hentningen med ERR_NETWORK_CHANGED. Så mangler spillets script, og siden bliver stående på "Henter…". Kun i det
    /// tilfælde hentes siden igen (højst tre gange); alle andre fejl får testen til at fejle som før.
    /// </summary>
    private Task OpenGameAsync(IPage page) => OpenAsync(page, fx.GameUrl, WaitUntilState.Load, _ => true);

    /// <summary>
    /// Som <see cref="OpenGameAsync"/> for en side, der kun har portalens script. Den hentes kun igen, når det var scriptet,
    /// der manglede: så er intet besøg talt endnu.
    /// </summary>
    private static Task OpenWithSdkAsync(IPage page, string url, WaitUntilState waitUntil = WaitUntilState.Load) =>
        OpenAsync(page, url, waitUntil, r => r.Url.EndsWith("/sdk/stjaer.js", StringComparison.Ordinal));

    private static async Task OpenAsync(IPage page, string url, WaitUntilState waitUntil, Func<IRequest, bool> needed)
    {
        var interrupted = false;
        void OnFailed(object? _, IRequest r) => interrupted |= needed(r) && r.Failure?.Contains("ERR_NETWORK_CHANGED") == true;
        page.RequestFailed += OnFailed;
        try
        {
            for (var attempt = 1; ; attempt++)
            {
                interrupted = false;
                try
                {
                    await page.GotoAsync(url, new() { WaitUntil = waitUntil });
                }
                catch (PlaywrightException e) when (attempt < 3 && e.Message.Contains("ERR_NETWORK_CHANGED"))
                {
                    continue;
                }
                if (!interrupted || attempt == 3) return;
            }
        }
        finally
        {
            page.RequestFailed -= OnFailed;
        }
    }

    private async Task SignInAsync(IPage page, string phone)
    {
        await page.GetByLabel("Mobilnummer").FillAsync(phone);
        await page.GetByRole(AriaRole.Button, new() { Name = "Send kode" }).ClickAsync();
        await page.WaitForURLAsync("**/log-ind/kode**", new() { WaitUntil = WaitUntilState.Commit });
        var code = CodeRegex().Match(fx.Sms.LastTo("+45" + phone)!.Text).Value;
        await page.GetByLabel("Kode fra SMS").FillAsync(code);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log ind" }).ClickAsync();
    }

    private static async Task AssertNoHorizontalScrollAsync(IPage page)
    {
        var overflow = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > window.innerWidth");
        Assert.False(overflow, "Siden kan scrolles vandret");
    }

    private static async Task ScreenshotAsync(IPage page, string device, string name)
    {
        var dir = Environment.GetEnvironmentVariable("SCREENSHOT_DIR");
        if (string.IsNullOrEmpty(dir)) return;
        Directory.CreateDirectory(dir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"{name}-{device.Replace(' ', '-').Replace("(", "").Replace(")", "")}.png"), FullPage = true });
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();
}
