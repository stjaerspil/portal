using Microsoft.AspNetCore.Hosting;
using Microsoft.Playwright;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Portalen med ét spil på kortet (i Hallen), som peger på en lokal side.</summary>
public sealed class MapFixture : BrowserFixture
{
    protected override void ConfigurePortal(IWebHostBuilder builder)
    {
        builder.UseSetting("FrontPage:Games:0:Place", "hallen");
        builder.UseSetting("FrontPage:Games:0:Name", "Testspil");
        builder.UseSetting("FrontPage:Games:0:Url", "/privatliv");
    }
}

/// <summary>Forsidens kort i en rigtig browser i telefon- og iPad-størrelse.</summary>
public class FrontPageMapTests(MapFixture fx) : IClassFixture<MapFixture>
{
    public static TheoryData<string> Devices => new() { "iPhone 13", "iPad (gen 7)", "iPad (gen 7) landscape" };

    private async Task<(IBrowserContext Context, IPage Page, List<string> Errors)> OpenAsync(string device, bool reducedMotion)
    {
        // Kopi: Devices giver den samme instans hver gang, så ændringer ville smitte af på andre tests.
        var options = new BrowserNewContextOptions(fx.Playwright.Devices[device])
        {
            ReducedMotion = reducedMotion ? ReducedMotion.Reduce : ReducedMotion.NoPreference,
        };
        var context = await fx.Browser.NewContextAsync(options);
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        // ERR_NETWORK_CHANGED kommer fra CI-maskinen, når Docker ændrer netværket under testen (som i AlleSpilTests).
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED")) errors.Add(m.Text); };
        page.PageError += (_, e) => errors.Add(e);
        page.Response += (_, r) => { if (r.Status >= 400) errors.Add($"{r.Status} {r.Url}"); };
        await page.GotoAsync(fx.BaseUrl + "/");
        return (context, page, errors);
    }

    private static Task KlarAsync(IPage page) => Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-kort", "klar");

    private static async Task<(float X, float Y)> PunktAsync(IPage page, string js)
    {
        var p = await page.EvaluateAsync<float[]>($"() => {{ const p = {js}; return [p.x, p.y]; }}");
        return (p[0], p[1]);
    }

    /// <summary>Flytter kortet, så stedet er midt på skærmen, og trykker på det med en finger.</summary>
    private static async Task TapAsync(IPage page, string place)
    {
        await page.EvaluateAsync("id => stjaerKort.seSted(id)", place);
        var (x, y) = await PunktAsync(page, $"stjaerKort.punkt('{place}')");
        await page.Touchscreen.TapAsync(x, y);
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Map_shows_all_places_and_tapping_a_game_opens_it(string device)
    {
        var (context, page, errors) = await OpenAsync(device, reducedMotion: true);
        await using var _ = context;
        var html = page.Locator("html");
        var steder = page.Locator("#kort-steder");

        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Stjær Spillet" })).ToBeVisibleAsync();
        await KlarAsync(page);
        await Assertions.Expect(steder.Locator("[data-id]")).ToHaveCountAsync(39);
        // Menuen øverst til højre: åbner ved tryk, og lukker igen ved tryk udenfor uden at ramme kortet.
        var om = page.GetByRole(AriaRole.Link, new() { Name = "Om.." });
        await Assertions.Expect(om).ToBeHiddenAsync();
        await page.GetByTestId("menu").TapAsync();
        await Assertions.Expect(om).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Log ind" })).ToBeVisibleAsync();
        await Assertions.Expect(om).ToHaveAttributeAsync("href", "/privatliv");
        Assert.True(await page.EvaluateAsync<bool>("() => { const r = document.querySelector('.menu-panel').getBoundingClientRect(); return r.left >= 0 && r.right <= innerWidth && r.bottom <= innerHeight; }"));
        var size = page.ViewportSize!;
        await page.Touchscreen.TapAsync(size.Width / 2f, size.Height * 0.75f);
        await Assertions.Expect(om).ToBeHiddenAsync();
        Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        // Spillet fra konfigurationen er et link; de andre steder er knapper. Både gamle og nye steder er med.
        await Assertions.Expect(steder.Locator("a[data-id=hallen]")).ToHaveTextAsync("Testspil");
        await Assertions.Expect(steder.Locator("a[data-id=hallen]")).ToHaveAttributeAsync("href", new System.Text.RegularExpressions.Regex("/privatliv$"));
        await Assertions.Expect(steder.Locator("button[data-id=kirken]")).ToHaveTextAsync("Kirken");
        await Assertions.Expect(steder.Locator("button[data-id=borgen]")).ToHaveTextAsync("Borgen");
        await Assertions.Expect(steder.Locator("button[data-id=gamleskole]")).ToHaveTextAsync("Den gamle skole");
        await Assertions.Expect(steder.Locator("button[data-id=racerbanen]")).ToHaveTextAsync("Racerbanen");
        await Assertions.Expect(steder.Locator("button[data-id=tivoli]")).ToHaveTextAsync("Tivoli");
        await Assertions.Expect(steder.Locator("button[data-id=skibet]")).ToHaveTextAsync("Sørøverskibet");
        // Kortet fylder skærmen, og siden kan ikke rulle. På oversigten er der ingen knap til at zoome ud.
        Assert.True(await page.EvaluateAsync<bool>("() => { const r = document.getElementById('kort').getBoundingClientRect(); return r.width === innerWidth && r.height === innerHeight && document.documentElement.scrollHeight <= innerHeight; }"));
        var ud = page.GetByTestId("kort-ud");
        await Assertions.Expect(ud).ToBeHiddenAsync();

        // Et tryk på oversigten zoomer ind på egnen og starter ikke et spil. Knappen zoomer ud igen.
        foreach (var (egn, sted) in new[] { ("tivoli", "pariserhjulet"), ("bjerg", "minen"), ("havn", "badeland"), ("station", "stationen"), ("land", "moellen"), ("by", "kirken") })
        {
            var (ex, ey) = await PunktAsync(page, $"stjaerKort.punkt('{sted}')");
            await page.Touchscreen.TapAsync(ex, ey);
            Assert.Equal(egn, await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
            await Assertions.Expect(html).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("kort-zoomet"));
            await Assertions.Expect(html).Not.ToHaveAttributeAsync("data-kort-boble", new System.Text.RegularExpressions.Regex(".+"));
            await Assertions.Expect(ud).ToBeVisibleAsync();
            var knap = await ud.BoundingBoxAsync();
            Assert.True(knap!.Width >= 64 && knap.Height >= 64);
            await ud.TapAsync();
            Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        }
        Assert.EndsWith("/", page.Url);

        // Inde på egnen: et sted uden spil hopper bare og viser sin boble.
        await TapAsync(page, "kirken");
        await Assertions.Expect(html).ToHaveAttributeAsync("data-kort-boble", "kirken");
        Assert.EndsWith("/", page.Url);
        // Bondegården ved Stjærvej kan også rammes (den står tæt på Kirken og Hallen), og det kan de nye steder.
        foreach (var sted in new[] { "bondegaarden", "racerbanen", "minen", "fyrtaarnet", "fabrikken", "haven", "skibet" })
        {
            await TapAsync(page, sted);
            await Assertions.Expect(html).ToHaveAttributeAsync("data-kort-boble", sted);
        }
        Assert.EndsWith("/", page.Url);

        // Et sted med spil åbner spillet.
        await TapAsync(page, "hallen");
        await page.WaitForURLAsync("**/privatliv");

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Cars_and_tractors_drive_on_the_roads()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: false);
        await using var _ = context;

        await KlarAsync(page);
        var before = await page.EvaluateAsync<string>("() => stjaerKort.vogne()");
        Assert.True(before.Split('|').Length >= 8);
        await page.WaitForFunctionAsync("before => stjaerKort.vogne() !== before", before);

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Zoomed_region_is_remembered_when_coming_back_from_a_game()
    {
        var (context, page, errors) = await OpenAsync("iPad (gen 7) landscape", reducedMotion: true);
        await using var _ = context;

        await KlarAsync(page);
        await TapAsync(page, "hallen");
        await page.WaitForURLAsync("**/privatliv");
        await page.GoBackAsync();
        await KlarAsync(page);
        Assert.Equal("by", await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        // En almindelig indlæsning starter på oversigten.
        await page.GotoAsync(fx.BaseUrl + "/");
        await KlarAsync(page);
        Assert.Null(await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Places_can_be_reached_with_the_keyboard()
    {
        var options = new BrowserNewContextOptions { ViewportSize = new() { Width = 1280, Height = 800 } };
        await using var context = await fx.Browser.NewContextAsync(options);
        var page = await context.NewPageAsync();
        await page.GotoAsync(fx.BaseUrl + "/");
        await KlarAsync(page);

        await page.Locator("#kort-steder [data-id=racerbanen]").FocusAsync();
        Assert.Equal("tivoli", await page.EvaluateAsync<string?>("() => stjaerKort.egn()"));
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-kort-boble", "racerbanen");
        await page.Locator("#kort-steder [data-id=hallen]").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForURLAsync("**/privatliv");
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Village_sounds_start_on_first_tap_and_the_menu_button_mutes_them(string device)
    {
        var (context, page, errors) = await OpenAsync(device, reducedMotion: true);
        await using var _ = context;
        var html = page.Locator("html");
        var lyd = page.GetByTestId("lyd");

        // Ingen lyd før første tryk (browsere tillader det ikke); første tryk starter den.
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "venter");
        await page.GetByTestId("menu").TapAsync();
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "spiller");
        await Assertions.Expect(lyd).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.True(await page.EvaluateAsync<bool>("() => { const r = document.querySelector('[data-lyd-knap]').getBoundingClientRect(); return r.left >= 0 && r.right <= innerWidth && r.bottom <= innerHeight && r.height >= 44; }"));

        // Knappen slukker lyden uden at lukke menuen, og valget huskes efter genindlæsning.
        await lyd.TapAsync();
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "fra");
        await Assertions.Expect(lyd).ToHaveAttributeAsync("aria-pressed", "false");
        await Assertions.Expect(lyd).ToContainTextAsync("Lyd er slukket");
        await page.ReloadAsync();
        await page.GetByTestId("menu").TapAsync();
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "fra");

        // Og tænder den igen.
        await lyd.TapAsync();
        await Assertions.Expect(html).ToHaveAttributeAsync("data-lyd", "spiller");
        await Assertions.Expect(lyd).ToContainTextAsync("Lyd er tændt");

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Without_javascript_the_games_are_ordinary_links()
    {
        var options = new BrowserNewContextOptions(fx.Playwright.Devices["iPhone 13"]) { JavaScriptEnabled = false };
        await using var context = await fx.Browser.NewContextAsync(options);
        var page = await context.NewPageAsync();
        await page.GotoAsync(fx.BaseUrl + "/");

        await page.GetByRole(AriaRole.Link, new() { Name = "Testspil" }).ClickAsync();
        await page.WaitForURLAsync("**/privatliv");
    }
}
