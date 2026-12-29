using Microsoft.AspNetCore.Hosting;
using Microsoft.Playwright;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Portalen med tre spil på kortet: Bondegården (nyhed, karrusel), Tog og et lille spil med ét billede.</summary>
public sealed class AlleSpilFixture : BrowserFixture
{
    protected override void ConfigurePortal(IWebHostBuilder builder)
    {
        string[][] games = [["kirken", "Klokkeringeren", "/spil/mini/klokkeringeren/"], ["gamleskole", "Tog", "/spil/tog/"], ["bondegaarden", "Gård", "/spil/bondegaarden/"]];
        for (var i = 0; i < games.Length; i++)
        {
            builder.UseSetting($"FrontPage:Games:{i}:Place", games[i][0]);
            builder.UseSetting($"FrontPage:Games:{i}:Name", games[i][1]);
            builder.UseSetting($"FrontPage:Games:{i}:Url", games[i][2]);
        }
    }
}

/// <summary>"Alle spil" fra menuen på kortet, i telefon- og iPad-størrelse.</summary>
public class AlleSpilTests(AlleSpilFixture fx) : IClassFixture<AlleSpilFixture>
{
    public static TheoryData<string> Devices => new() { "iPhone 13", "iPad (gen 7)", "iPad (gen 7) landscape" };

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Menu_opens_all_games_and_the_carousel_can_be_swiped(string device)
    {
        var context = await fx.Browser.NewContextAsync(new BrowserNewContextOptions(fx.Playwright.Devices[device]) { ReducedMotion = ReducedMotion.Reduce });
        await using var _ = context;
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        // ERR_NETWORK_CHANGED kommer fra CI-maskinen, når Docker ændrer netværket under testen (en anden testpakke starter
        // PostgreSQL samtidig). Det er ikke en fejl i siden; alle svar med fejlkode fanges stadig af Response nedenfor.
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED")) errors.Add(m.Text); };
        page.PageError += (_, e) => errors.Add(e);
        page.Response += (_, r) => { if (r.Status >= 400 && !r.Url.Contains("/spil/")) errors.Add($"{r.Status} {r.Url}"); };

        await page.GotoAsync(fx.BaseUrl + "/");
        await page.GetByTestId("menu").TapAsync();
        await page.GetByTestId("alle-spil-link").TapAsync();
        await page.WaitForURLAsync("**/alle-spil");

        var kort = page.GetByTestId("alle-spil").GetByTestId("spilkort");
        await Assertions.Expect(kort).ToHaveCountAsync(3);
        await Assertions.Expect(kort.Nth(0)).ToHaveAttributeAsync("data-url", "/spil/bondegaarden/");
        await Assertions.Expect(kort.Nth(0).GetByTestId("nyhed")).ToBeVisibleAsync();
        await Assertions.Expect(kort.Nth(1)).ToHaveAttributeAsync("data-url", "/spil/tog/");
        await Assertions.Expect(kort.Nth(2).Locator(".spilkort-prik")).ToHaveCountAsync(0);
        // Alle billeder på første kort er hentet, når man skubber; det første vises med det samme.
        Assert.True(await kort.Nth(0).Locator("img").First.EvaluateAsync<bool>("i => i.complete && i.naturalWidth > 0"));
        // Intet stikker ud til siden.
        Assert.True(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= innerWidth"));
        // Spil-knapperne er store nok til en finger.
        var knap = await kort.Nth(0).Locator(".spilkort-spil").BoundingBoxAsync();
        Assert.NotNull(knap);
        Assert.True(knap.Height >= 64, $"Knappen er {knap.Height} høj");
        // Sektionen "Undervejs" ligger under spillene; Prøv-knapperne er lige så store, og det sidste spil har ingen links.
        var undervejs = page.GetByTestId("undervejs").GetByTestId("spilkort");
        await Assertions.Expect(undervejs).ToHaveCountAsync(10);
        await Assertions.Expect(undervejs.Locator(".spilkort-spil")).ToHaveCountAsync(9);
        Assert.True((await undervejs.Nth(0).Locator(".spilkort-spil").BoundingBoxAsync())!.Height >= 64);
        await Assertions.Expect(undervejs.Nth(9).GetByTestId("kommer-snart")).ToBeVisibleAsync();
        await Assertions.Expect(undervejs.Nth(9).Locator("a[href]")).ToHaveCountAsync(0);
        await Screenshot(page, device, "alle-spil");

        // Tryk på den anden prik: karrusellen skifter billede, og prikken bliver aktiv.
        await kort.Nth(0).Locator(".spilkort-prik").Nth(1).TapAsync();
        await Assertions.Expect(kort.Nth(0).Locator(".spilkort-prik").Nth(1)).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("aktiv"));
        Assert.True(await kort.Nth(0).Locator("[data-karrusel]").EvaluateAsync<bool>("b => b.scrollLeft > b.clientWidth / 2"));
        await Screenshot(page, device, "alle-spil-karrusel");

        Assert.Empty(errors);
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public async Task Read_more_opens_the_game_page_with_tables_and_music(string device)
    {
        var context = await fx.Browser.NewContextAsync(new BrowserNewContextOptions(fx.Playwright.Devices[device]) { ReducedMotion = ReducedMotion.Reduce });
        await using var _ = context;
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED")) errors.Add(m.Text); };
        page.PageError += (_, e) => errors.Add(e);
        page.Response += (_, r) => { if (r.Status >= 400 && !r.Url.Contains("/spil/")) errors.Add($"{r.Status} {r.Url}"); };

        await page.GotoAsync(fx.BaseUrl + "/alle-spil");
        await page.GetByTestId("spilkort").Nth(0).GetByTestId("laes-mere").TapAsync();
        await page.WaitForURLAsync("**/alle-spil/bondegaarden");

        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Bondegården", Level = 1 })).ToBeVisibleAsync();
        Assert.True(await page.Locator(".spilside-billede").EvaluateAsync<bool>("i => i.complete && i.naturalWidth > 0"));
        Assert.True(await page.Locator(".spilside-tekst table").CountAsync() >= 4);
        await Assertions.Expect(page.GetByTestId("musik").Locator("audio")).ToHaveCountAsync(19);
        // Siden ruller aldrig til siden, heller ikke med brede tabeller på telefon.
        Assert.True(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= innerWidth"));
        await Screenshot(page, device, "spilside-gaard");
        // Tilbage-pilen går til alle spil.
        await Assertions.Expect(page.GetByTestId("tilbage")).ToHaveAttributeAsync("href", "/alle-spil");
        Assert.Empty(errors);
    }

    private static async Task Screenshot(IPage page, string device, string name)
    {
        var dir = Environment.GetEnvironmentVariable("SCREENSHOT_DIR");
        if (string.IsNullOrEmpty(dir)) return;
        Directory.CreateDirectory(dir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"{name}-{device.Replace(' ', '-').Replace("(", "").Replace(")", "")}.png"), FullPage = true });
    }
}
