using System.Net;

namespace Stjaerspil.Portal.IntegrationTests;

public class SeoTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Front_page_has_description_canonical_open_graph_and_site_name()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("<meta name=\"description\" content=\"Stjær Spillet er et gratis spilunivers for børn", html);
        Assert.Contains("<link rel=\"canonical\" href=\"https://stjaerspillet.dk/\" />", html);
        Assert.Contains("<meta property=\"og:image\" content=\"https://stjaerspillet.dk/img/del.jpg\" />", html);
        Assert.Contains("<script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@type\":\"WebSite\"", html);
        Assert.DoesNotContain("noindex", html);
    }

    [Fact]
    public async Task Login_page_is_not_indexed()
    {
        var html = await factory.CreateClient().GetStringAsync("/log-ind", Ct);

        Assert.Contains("<meta name=\"robots\" content=\"noindex\" />", html);
        Assert.DoesNotContain("rel=\"canonical\"", html);
    }

    [Fact]
    public async Task Robots_and_sitemap_are_served()
    {
        var client = factory.CreateClient();

        var robots = await client.GetAsync("/robots.txt", Ct);
        var sitemap = await client.GetAsync("/sitemap.xml", Ct);

        Assert.Equal(HttpStatusCode.OK, robots.StatusCode);
        Assert.Contains("Sitemap: https://stjaerspillet.dk/sitemap.xml", await robots.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.OK, sitemap.StatusCode);
        Assert.Equal("application/xml", sitemap.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<loc>https://stjaerspillet.dk/alle-spil</loc>", await sitemap.Content.ReadAsStringAsync(Ct));
    }
}
