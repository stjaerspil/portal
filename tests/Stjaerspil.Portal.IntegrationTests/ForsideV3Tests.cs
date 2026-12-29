using System.Net;
using Microsoft.AspNetCore.Hosting;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.IntegrationTests;

public class ForsideV3Tests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient Client(params string[] urls) => factory.WithWebHostBuilder(b =>
    {
        for (var i = 0; i < urls.Length; i++)
        {
            b.UseSetting($"FrontPage:Games:{i}:Place", FrontPageGames.Places[i]);
            b.UseSetting($"FrontPage:Games:{i}:Name", $"Spil <{i}>");
            b.UseSetting($"FrontPage:Games:{i}:Url", urls[i]);
        }
    }).CreateClient();

    [Fact]
    public async Task Page_shows_the_games_and_is_not_for_search_engines()
    {
        var html = await Client("/spil/aoe1/", "/spil/aoe2/", "/spil/pizza/", "/spil/nyt/", "/spil/mini/fiskeren/").GetStringAsync("/forside-v3", Ct);

        Assert.Contains("href=\"/spil/aoe1/\" aria-label=\"Age of Stjær I\"", WebUtility.HtmlDecode(html));
        Assert.Contains("href=\"/spil/aoe2/\" aria-label=\"Age of Stjær II\"", WebUtility.HtmlDecode(html));
        Assert.Contains("href=\"/spil/pizza/\"", html);
        Assert.Contains("Spil &lt;3&gt;", html);
        Assert.DoesNotContain("fiskeren", html);
        Assert.DoesNotContain("data-valgt", html);
        Assert.Contains("name=\"robots\" content=\"noindex\"", html);
        // CSP tillader hverken inline scripts eller style-attributter.
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain(" style=\"", html);
    }

    [Theory]
    [InlineData("dyr", true)]
    [InlineData("\"><b>", false)]
    public async Task A_kind_can_be_chosen_without_javascript(string kind, bool known)
    {
        var html = await Client("/spil/ormen/").GetStringAsync($"/forside-v3?slags={Uri.EscapeDataString(kind)}", Ct);

        Assert.Equal(known, html.Contains("data-valgt=\"dyr\" data-gitter=\"3\""));
        Assert.DoesNotContain("><b>", html);
    }

    [Fact]
    public async Task Every_picture_exists_in_both_sizes()
    {
        var client = factory.CreateClient();
        foreach (var icon in GameShelf.Icons)
        foreach (var width in new[] { 320, 640 })
            Assert.Equal("image/webp", (await client.GetAsync($"/img/forside/{icon}-{width}.webp", Ct)).Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task The_map_is_still_the_front_page_and_does_not_link_to_the_new_one()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("<canvas id=\"kort\"", html);
        Assert.DoesNotContain("forside-v3", html);
    }
}
