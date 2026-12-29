using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Xml.Linq;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application;
using Stjaerspil.Portal.Web.FrontPage;
using Stjaerspil.Portal.Web.Pages.AlleSpil;

namespace Stjaerspil.Portal.Web.Hosting;

/// <summary>
/// Det, søgemaskiner og delte links ser: beskrivelse, kanonisk adresse, Open Graph, strukturerede data,
/// robots.txt og sitemap.xml. Kun de offentlige sider (forsiden, Alle spil og Om) skal findes på Google;
/// login, profiler, admin og fejlsider får noindex.
/// </summary>
public static class Seo
{
    public const string SiteName = "Stjær Spillet";

    /// <summary>Andre måder at skrive navnet på, som folk søger efter.</summary>
    public static readonly IReadOnlyList<string> AlternateNames = ["Stjær spillet", "Stjaer Spillet", "stjaerspillet.dk"];

    public const string DefaultDescription =
        "Stjær Spillet er et gratis spilunivers for børn i Stjær ved Galten. Tryk på et hus på kortet over byen og spil: " +
        "byg en by, pas en bondegård, kør med tog, leg DJ og meget mere. Uden reklamer og uden køb.";

    /// <summary>Billedet, der vises, når et link deles (1200x630).</summary>
    public const string ShareImage = "/img/del.jpg";

    /// <summary>Sider, der må findes på Google. Alt andet får noindex.</summary>
    public static bool IsIndexed(string? path)
    {
        var p = (path ?? "").TrimEnd('/').ToLowerInvariant();
        return p is "" or "/alle-spil" or "/privatliv" || p.StartsWith("/alle-spil/", StringComparison.Ordinal);
    }

    /// <summary>Sidens fulde adresse på det kanoniske domæne, fx https://stjaerspillet.dk/alle-spil.</summary>
    public static string BaseUrl(HttpContext context)
    {
        var host = context.RequestServices.GetRequiredService<IOptions<PortalOptions>>().Value.CanonicalHost;
        return string.IsNullOrWhiteSpace(host)
            ? $"{context.Request.Scheme}://{context.Request.Host}"
            : $"https://{host.Trim().TrimEnd('/')}";
    }

    public static string Absolute(HttpContext context, string path) =>
        path.StartsWith("http", StringComparison.Ordinal) ? path : BaseUrl(context) + path;

    /// <summary>De offentlige sider i sitemap.xml: forsiden, Alle spil, Minispil, en side pr. spil på kortet og Om.</summary>
    public static IReadOnlyList<string> SitemapPaths(IEnumerable<GameLink> onMap)
    {
        var games = GameCatalog.ForOverview(onMap);
        return
        [
            "/",
            "/alle-spil",
            .. GameCatalog.GroupMiniGames(games).Where(g => g.IsGroup).Select(g => g.Url),
            .. games.Where(g => SpilModel.HasPage(g)).Select(g => $"/alle-spil/{g.Slug}"),
            "/privatliv",
        ];
    }

    public static string Sitemap(string baseUrl, IEnumerable<string> paths)
    {
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XElement(ns + "urlset", paths.Select(p => new XElement(ns + "url", new XElement(ns + "loc", baseUrl + p)))));
        return doc.Declaration + "\n" + doc.Root;
    }

    public static string Robots(string baseUrl) =>
        $"""
        User-agent: *
        Disallow: /admin
        Disallow: /api/
        Allow: /

        Sitemap: {baseUrl}/sitemap.xml

        """;

    public static IEndpointRouteBuilder MapSeo(this IEndpointRouteBuilder app)
    {
        app.MapGet("/robots.txt", (HttpContext c) => Results.Text(Robots(BaseUrl(c)), "text/plain; charset=utf-8"));
        app.MapGet("/sitemap.xml", (HttpContext c, FrontPageGames games) =>
            Results.Text(Sitemap(BaseUrl(c), SitemapPaths(games.Get())), "application/xml; charset=utf-8"));
        return app;
    }

    // Strukturerede data (JSON-LD). < > & skrives som \u003C osv., så teksten aldrig kan lukke script-blokken.
    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = false,
    };

    /// <summary>Forsiden: hjemmesidens navn (Google bruger det som sidenavn i søgeresultatet).</summary>
    public static string WebSiteJson(string baseUrl, string description) => JsonSerializer.Serialize(new Dictionary<string, object>
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "WebSite",
        ["name"] = SiteName,
        ["alternateName"] = AlternateNames,
        ["url"] = baseUrl + "/",
        ["inLanguage"] = "da",
        ["description"] = description,
    }, Json);

    /// <summary>Et spils side: navn, beskrivelse, billede og at det er gratis i browseren.</summary>
    public static string GameJson(string baseUrl, GameInfo game) => JsonSerializer.Serialize(new Dictionary<string, object>
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "VideoGame",
        ["name"] = game.Title,
        ["description"] = game.Description,
        ["url"] = $"{baseUrl}/alle-spil/{game.Slug}",
        ["image"] = game.Images.Select(i => baseUrl + i).ToArray(),
        ["inLanguage"] = "da",
        ["gamePlatform"] = "Webbrowser",
        ["applicationCategory"] = "Game",
        ["operatingSystem"] = "Web",
        ["isAccessibleForFree"] = true,
        ["offers"] = new Dictionary<string, object> { ["@type"] = "Offer", ["price"] = "0", ["priceCurrency"] = "DKK" },
        ["isPartOf"] = new Dictionary<string, object> { ["@type"] = "WebSite", ["name"] = SiteName, ["url"] = baseUrl + "/" },
    }, Json);
}
