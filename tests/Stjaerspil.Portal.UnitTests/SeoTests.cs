using System.Text.Json;
using System.Xml.Linq;
using Stjaerspil.Portal.Web.FrontPage;
using Stjaerspil.Portal.Web.Hosting;

namespace Stjaerspil.Portal.UnitTests;

public class SeoTests
{
    private static GameLink Link(string url) => new() { Place = "kirken", Name = "Spil", Url = url };

    [Theory]
    [InlineData("/", true)]
    [InlineData("", true)]
    [InlineData("/alle-spil", true)]
    [InlineData("/alle-spil/hullet", true)]
    [InlineData("/privatliv", true)]
    [InlineData("/log-ind", false)]
    [InlineData("/min-side", false)]
    [InlineData("/profil/ny", false)]
    [InlineData("/admin", false)]
    [InlineData("/slet", false)]
    [InlineData("/alle-spillene", false)]
    public void Only_public_pages_are_indexed(string path, bool indexed) =>
        Assert.Equal(indexed, Seo.IsIndexed(path));

    [Fact]
    public void Sitemap_lists_front_page_overview_each_game_page_and_about()
    {
        var paths = Seo.SitemapPaths([Link("/spil/tog/"), Link("/spil/hullet/"), Link("/spil/nyt/")]);

        // Hullet er nyhed og kommer først; et spil uden side kommer ikke med.
        Assert.Equal(["/", "/alle-spil", "/alle-spil/hullet", "/alle-spil/tog", "/privatliv"], paths);
    }

    [Fact]
    public void Sitemap_lists_the_page_with_the_mini_games() =>
        Assert.Equal(["/", "/alle-spil", "/alle-spil/mini", "/alle-spil/mini/klokkeringeren", "/alle-spil/mini/fiskeren", "/privatliv"],
            Seo.SitemapPaths([Link("/spil/mini/fiskeren/"), Link("/spil/mini/klokkeringeren/")]));

    [Fact]
    public void Sitemap_is_valid_xml_with_absolute_addresses()
    {
        var xml = XDocument.Parse(Seo.Sitemap("https://stjaerspillet.dk", ["/", "/alle-spil"]));
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

        Assert.Equal(["https://stjaerspillet.dk/", "https://stjaerspillet.dk/alle-spil"],
            xml.Root!.Elements(ns + "url").Select(u => u.Element(ns + "loc")!.Value));
    }

    [Fact]
    public void Robots_points_to_sitemap_and_keeps_admin_and_api_out()
    {
        var robots = Seo.Robots("https://stjaerspillet.dk");

        Assert.Contains("Sitemap: https://stjaerspillet.dk/sitemap.xml", robots);
        Assert.Contains("Disallow: /admin", robots);
        Assert.Contains("Disallow: /api/", robots);
        Assert.DoesNotContain("Disallow: /\n", robots);
    }

    [Fact]
    public void Structured_data_cannot_close_the_script_block()
    {
        var game = new GameInfo("/spil/x/", "Spil </script><b>", "A & B", ["/img/spil/x-1.jpg"]);
        var json = Seo.GameJson("https://stjaerspillet.dk", game);

        Assert.DoesNotContain("<", json);
        var doc = JsonDocument.Parse(json).RootElement;
        Assert.Equal("Spil </script><b>", doc.GetProperty("name").GetString());
        Assert.Equal("https://stjaerspillet.dk/alle-spil/x", doc.GetProperty("url").GetString());
        Assert.Equal("https://stjaerspillet.dk/img/spil/x-1.jpg", doc.GetProperty("image")[0].GetString());
    }

    [Fact]
    public void Website_data_names_the_site_and_its_spellings()
    {
        var doc = JsonDocument.Parse(Seo.WebSiteJson("https://stjaerspillet.dk", "Beskrivelse")).RootElement;

        Assert.Equal("WebSite", doc.GetProperty("@type").GetString());
        Assert.Equal("Stjær Spillet", doc.GetProperty("name").GetString());
        Assert.Equal("https://stjaerspillet.dk/", doc.GetProperty("url").GetString());
        Assert.Contains("Stjaer Spillet", doc.GetProperty("alternateName").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public void Share_image_exists()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Stjaerspil.Portal.slnx"))) dir = dir.Parent;
        Assert.True(File.Exists(Path.Combine(dir!.FullName, "src", "Stjaerspil.Portal.Web", "wwwroot", Seo.ShareImage.TrimStart('/'))));
    }
}
