using Microsoft.AspNetCore.Hosting;
using Microsoft.Playwright;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Portalen med alle de udgivne spil, som de står i driften, og ét nyt spil, forsiden ikke kender.</summary>
public sealed class ForsideV3Fixture : BrowserFixture
{
    public static readonly string[] Games =
        ["aoe1", "aoe2", "fabrikken", "tog", "expressen", "grand-prix", "bondegaarden", "vovsen-bella", "ormen", "braetspil", "hovedbrud", "ryd-op", "pizza", "dj", "hullet", "dinokamp", "dyrefrisoeren", "mine", "tivoli", "dinomuseet", "nyt"];

    protected override void ConfigurePortal(IWebHostBuilder builder)
    {
        for (var i = 0; i < Games.Length; i++)
        {
            builder.UseSetting($"FrontPage:Games:{i}:Place", Web.FrontPage.FrontPageGames.Places[i]);
            builder.UseSetting($"FrontPage:Games:{i}:Name", $"Spil {i}");
            builder.UseSetting($"FrontPage:Games:{i}:Url", $"/spil/{Games[i]}/");
        }
    }
}

/// <summary>Den nye forside (/forside-v3): alt er på skærmen på én gang, og alt kan rammes med en finger.</summary>
public class ForsideV3Tests(ForsideV3Fixture fx) : IClassFixture<ForsideV3Fixture>
{
    private const string Targets = ".v3-knap, a.v3-kort, .v3-del";

    // Hvert mål, der kan ses: hele målet er på skærmen og mindst 64 punkter, og intet andet ligger over midten af det.
    // Størrelsen er den uden tryk: et mål, der lige er rørt, er kort lidt mindre.
    private const string Check = """
        sel => [...document.querySelectorAll(sel)].filter(e => e.offsetParent).filter(e => {
          const r = e.getBoundingClientRect(), top = document.elementFromPoint(r.x + r.width / 2, r.y + r.height / 2);
          return Math.min(e.offsetWidth, e.offsetHeight) < 64 || r.x < 0 || r.y < 0 || r.right > innerWidth || r.bottom > innerHeight || !e.contains(top);
        }).map(e => e.outerHTML.slice(0, 90))
        """;

    [Theory]
    [InlineData("iPhone 13")]
    [InlineData("iPhone 13 landscape")]
    [InlineData("iPad (gen 7)")]
    [InlineData("iPad (gen 7) landscape")]
    public async Task All_games_fit_on_the_screen_and_a_kind_can_be_chosen(string device)
    {
        var context = await fx.Browser.NewContextAsync(new BrowserNewContextOptions(fx.Playwright.Devices[device]) { ReducedMotion = ReducedMotion.Reduce });
        await using var _ = context;
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.Console += (_, m) => { if (m.Type == "error" && !m.Text.Contains("ERR_NETWORK_CHANGED")) errors.Add(m.Text); };
        page.PageError += (_, e) => errors.Add(e);
        page.Response += (_, r) => { if (r.Status >= 400) errors.Add($"{r.Status} {r.Url}"); };

        await page.GotoAsync(fx.BaseUrl + "/forside-v3");
        var visible = page.Locator(".v3-felt:visible");
        await Assertions.Expect(visible).ToHaveCountAsync(14);
        Assert.Empty(await page.EvaluateAsync<string[]>(Check, Targets));
        Assert.True(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= innerWidth && document.documentElement.scrollHeight <= innerHeight"));

        // "Leg" har to spil mere, end der er plads til på forsiden.
        var leg = page.Locator(".v3-knap[data-slags=leg]");
        await leg.TapAsync();
        await Assertions.Expect(visible).ToHaveCountAsync(5);
        await Assertions.Expect(page).ToHaveURLAsync(fx.BaseUrl + "/forside-v3?slags=leg");
        Assert.Empty(await page.EvaluateAsync<string[]>(Check, Targets + ", .v3-hjem"));

        // Dyrene har to mere.
        await page.Locator(".v3-knap[data-slags=dyr]").TapAsync();
        await Assertions.Expect(visible).ToHaveCountAsync(5);
        Assert.Empty(await page.EvaluateAsync<string[]>(Check, Targets + ", .v3-hjem"));

        await page.Locator(".v3-knap[data-slags=byg]").TapAsync();
        await Assertions.Expect(visible).ToHaveCountAsync(4);
        Assert.Empty(await page.EvaluateAsync<string[]>(Check, Targets + ", .v3-hjem"));

        // Browserens tilbage-knap går et skridt, og huset går til hele forsiden.
        await page.GoBackAsync();
        await Assertions.Expect(visible).ToHaveCountAsync(5);
        await page.GetByTestId("v3-hjem").TapAsync();
        await Assertions.Expect(visible).ToHaveCountAsync(14);
        Assert.Empty(errors);

        // De to halvdele af Age of Stjær går til hvert sit spil.
        await page.GetByLabel("Age of Stjær II", new() { Exact = true }).TapAsync();
        await page.WaitForURLAsync("**/spil/aoe2/");
    }
}
