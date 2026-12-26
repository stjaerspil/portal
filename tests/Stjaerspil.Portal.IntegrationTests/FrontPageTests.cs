using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace Stjaerspil.Portal.IntegrationTests;

public class FrontPageTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Front_page_has_map_title_and_the_usual_links()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("<canvas id=\"kort\"", html);
        Assert.Contains("/js/verden.", html);
        Assert.Contains("/js/kort-data.", html);
        Assert.Contains("Stjær Spillet</h1>", html);
        Assert.Contains("/js/kort.", html);
        Assert.Contains("/css/kort.", html);
        Assert.Contains("href=\"/log-ind\"", html);
        Assert.Contains("href=\"/privatliv\"", html);
        // CSP tillader hverken inline scripts eller style-attributter.
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain(" style=\"", html);
    }

    [Fact]
    public async Task Map_script_and_styles_are_served()
    {
        var client = factory.CreateClient();

        var script = await client.GetAsync("/js/kort.js", Ct);
        var styles = await client.GetAsync("/css/kort.css", Ct);
        var world = await client.GetAsync("/js/verden.js", Ct);
        var data = await client.GetStringAsync("/js/kort-data.js", Ct);

        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Contains("javascript", script.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.OK, styles.StatusCode);
        Assert.Equal(HttpStatusCode.OK, world.StatusCode);
        // Billedarkene, som tegneværktøjet (tools/kort) har lavet, findes i alle tre størrelser.
        foreach (var size in new[] { "lille", "mellem", "stor" })
        {
            var sheet = await client.GetAsync($"/kort/ark-0-{size}.webp", Ct);
            Assert.Equal(HttpStatusCode.OK, sheet.StatusCode);
            Assert.Equal("image/webp", sheet.Content.Headers.ContentType?.MediaType);
        }
        Assert.Contains("StjaerKortData", data);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/js/ikoner.js", Ct)).StatusCode);
        // Et spils ikon, og den låste udgave, som iPad-appen bruger.
        foreach (var file in new[] { "ikon-hallen-mellem", "laast-hallen-mellem", "baever-mellem" })
            Assert.Equal("image/webp", (await client.GetAsync($"/kort/{file}.webp", Ct)).Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Games_come_from_configuration_and_untrusted_ones_are_left_out()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("FrontPage:Games:0:Place", "tavernaen");
            b.UseSetting("FrontPage:Games:0:Name", "Testspil <1>");
            b.UseSetting("FrontPage:Games:0:Url", "/spil/test/");
            b.UseSetting("FrontPage:Games:1:Place", "kirken");
            b.UseSetting("FrontPage:Games:1:Name", "Fremmed");
            b.UseSetting("FrontPage:Games:1:Url", "https://evil.example/");
            b.UseSetting("FrontPage:Games:2:Place", "raadhuset");
            b.UseSetting("FrontPage:Games:2:Name", "Ukendt sted");
            b.UseSetting("FrontPage:Games:2:Url", "/spil/test/");
        });

        var html = await app.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("href=\"/spil/test/\" data-sted=\"tavernaen\">Testspil &lt;1&gt;</a>", html);
        Assert.DoesNotContain("evil.example", html);
        Assert.DoesNotContain("Ukendt sted", html);
    }

    [Fact]
    public async Task Without_games_the_list_is_empty()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.DoesNotContain("data-sted=", html);
    }
}
