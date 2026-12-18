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

    private static async Task TapAsync(IPage page, string place)
    {
        var box = await page.Locator($".bld[data-id={place}] .wob").BoundingBoxAsync();
        Assert.NotNull(box);
        await page.Touchscreen.TapAsync(box.X + box.Width / 2, box.Y + box.Height * 0.6f);
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Map_shows_all_places_and_tapping_a_game_opens_it(string device)
    {
        var (context, page, errors) = await OpenAsync(device, reducedMotion: true);
        await using var _ = context;

        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Stjær Spillet" })).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("#kort .bld")).ToHaveCountAsync(16);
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
        await Assertions.Expect(page.Locator("#kort .bub")).ToHaveCountAsync(0);
        // Spillet fra konfigurationen er et link på kortet; de andre steder er knapper.
        await Assertions.Expect(page.Locator(".bld[data-id=hallen]")).ToHaveAttributeAsync("role", "link");
        await Assertions.Expect(page.Locator(".bld[data-id=hallen]")).ToHaveAttributeAsync("aria-label", "Testspil");
        await Assertions.Expect(page.Locator(".bld[data-id=kirken]")).ToHaveAttributeAsync("role", "button");
        await Assertions.Expect(page.Locator(".bld[data-id=borgen]")).ToHaveAttributeAsync("aria-label", "Borgen");
        await Assertions.Expect(page.Locator(".bld[data-id=gamleskole]")).ToHaveAttributeAsync("aria-label", "Den gamle skole");
        await Assertions.Expect(page.Locator(".bld[data-id=spejderhytten]")).ToHaveAttributeAsync("aria-label", "Spejderhytten");
        await Assertions.Expect(page.Locator(".bld[data-id=hullet]")).ToHaveAttributeAsync("aria-label", "Hullet");
        // Ormen bugter sig i Regnvandssøen mod nordøst.
        await Assertions.Expect(page.Locator(".bld[data-id=engsoeen]")).ToHaveAttributeAsync("aria-label", "Regnvandssøen");
        await Assertions.Expect(page.Locator(".bld[data-id=engsoeen] .orm-hoved")).ToHaveCountAsync(1);
        // Diskokuglen hænger ved Spejderhytten (DJ Stjær).
        await Assertions.Expect(page.Locator(".bld[data-id=spejderhytten] .disko")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(".bld[data-id=spejderhytten] .disko-lys")).ToHaveCountAsync(5);
        await Assertions.Expect(page.Locator("#kort .mark")).ToHaveCountAsync(1);
        // Kortet fylder skærmen, og siden kan ikke rulle.
        Assert.True(await page.EvaluateAsync<bool>("() => { const r = document.getElementById('kort').getBoundingClientRect(); return r.width === innerWidth && r.height === innerHeight && document.documentElement.scrollHeight <= innerHeight; }"));

        // Et sted uden spil hopper bare.
        await TapAsync(page, "kirken");
        await Assertions.Expect(page.Locator("#kort .bub")).ToHaveCountAsync(1);
        Assert.EndsWith("/", page.Url);
        // Bondegården ved Stjærvej kan også rammes (den står tæt på Kirken og Hallen).
        await Assertions.Expect(page.Locator("#kort .bub")).ToHaveCountAsync(0);
        await TapAsync(page, "bondegaarden");
        await Assertions.Expect(page.Locator("#kort .bub")).ToHaveCountAsync(1);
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

        await Assertions.Expect(page.Locator("#vEW > g, #vNS > g")).ToHaveCountAsync(10);
        const string positions = "() => [...document.querySelectorAll('#vEW > g, #vNS > g')].map(g => g.getAttribute('transform') + g.style.display).join('|')";
        var before = await page.EvaluateAsync<string>(positions);
        await page.WaitForFunctionAsync($"before => ({positions})() !== before", before);

        Assert.Empty(errors);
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
