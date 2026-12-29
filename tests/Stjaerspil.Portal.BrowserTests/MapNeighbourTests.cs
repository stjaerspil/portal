using Microsoft.AspNetCore.Hosting;
using Microsoft.Playwright;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>Et spil på alle de steder, der kan få et ikon, så ikonerne står tæt.</summary>
public sealed class CrowdedMapFixture : BrowserFixture
{
    protected override void ConfigurePortal(IWebHostBuilder builder)
    {
        for (var n = 0; n < Stjaerspil.Portal.Web.FrontPage.FrontPageGames.Places.Count; n++)
        {
            builder.UseSetting($"FrontPage:Games:{n}:Place", Stjaerspil.Portal.Web.FrontPage.FrontPageGames.Places[n]);
            builder.UseSetting($"FrontPage:Games:{n}:Name", $"Spil {n}");
            builder.UseSetting($"FrontPage:Games:{n}:Url", "/privatliv");
        }
    }
}

/// <summary>
/// Et tryk lige ved siden af et ikon åbner aldrig spillet i huset bagved (games#288). Skolens hus ligger bag Bålhyttens ikon og vandt før, når
/// fingeren ramte lige over ikonet, mens det var låst. Låste ikoner findes kun i iPad-appen, som bruger samme kort, så her låses de i siden.
/// </summary>
public class MapNeighbourTests(CrowdedMapFixture fx) : IClassFixture<CrowdedMapFixture>
{
    [Theory]
    [InlineData(1133, 744, true)]
    [InlineData(1180, 820, true)]
    [InlineData(1180, 820, false)]
    [InlineData(390, 844, false)]
    public async Task Tap_just_beside_an_icon_never_opens_the_neighbour(int width, int height, bool locked)
    {
        await using var context = await fx.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height }, ReducedMotion = ReducedMotion.Reduce });
        var page = await context.NewPageAsync();
        if (locked)
            await page.RouteAsync(fx.BaseUrl + "/", async route =>
            {
                var svar = await route.FetchAsync();
                await route.FulfillAsync(new() { Response = svar, Body = (await svar.TextAsync()).Replace("data-sted=", "data-laast data-sted=") });
            });
        await page.GotoAsync(fx.BaseUrl + "/");
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-kort", "klar");

        var (antal, galt) = await MaalAsync(page);
        Assert.True(antal > 15, $"Kun {antal} ikoner");
        Assert.Empty(galt);
    }

    /// <summary>Trykker rundt om alle ikoner, også lidt uden for kanten.</summary>
    private static async Task<(int Antal, string[] Galt)> MaalAsync(IPage page)
    {
        var svar = await page.EvaluateAsync<string[]>("""
            () => {
              const ikoner = stjaerKort.ikoner().map(i => i.id), galt = [];
              for (const id of ikoner) {
                stjaerKort.seSted(id);
                const p = stjaerKort.punkt(id);
                for (let langt = 10; langt <= 55; langt += 5) for (const [dx, dy] of [[0, -1], [0, 1], [-1, 0], [1, 0]]) {
                  const x = p.x + dx * langt, y = p.y + dy * langt, ramt = stjaerKort.stedVed(x, y);
                  if (!ramt || ramt === id || !ikoner.includes(ramt)) continue;
                  const q = stjaerKort.punkt(ramt);
                  // Trykket er tæt på dette ikon, men et sted, hvis ikon er langt væk, svarer
                  if (Math.hypot(q.x - x, q.y - y) > langt + 40) galt.push(`${id} ${dx * langt},${dy * langt}: ${ramt}`);
                }
              }
              return [String(ikoner.length), ...galt];
            }
            """);
        return (int.Parse(svar[0]), svar[1..]);
    }
}
