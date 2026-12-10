namespace Stjaerspil.Portal.Web.FrontPage;

/// <summary>Et spil på siden "Alle spil": titel, kort beskrivelse til den voksne og skærmbilleder.</summary>
/// <param name="Url">Samme sti som spillets FrontPage__Games__N__Url, fx "/spil/gaard/".</param>
/// <param name="Images">Stier under wwwroot, fx "/img/spil/gaard-1.jpg". Flere billeder giver en karrusel.</param>
/// <param name="IsNew">Vises øverst med mærket "Nyhed".</param>
public sealed record GameInfo(string Url, string Title, string Description, IReadOnlyList<string> Images, bool IsNew = false);

/// <summary>
/// Teksterne og billederne til "Alle spil". Kun spil, der også står i konfigurationen (er på kortet), vises,
/// så et spil forsvinder fra oversigten, når det tages af kortet. Et spil på kortet uden en linje her vises med sit navn alene.
/// </summary>
public static class GameCatalog
{
    public static readonly IReadOnlyList<GameInfo> All =
    [
        new("/spil/gaard/", "Bondegården",
            "Så og høst på din egen gård, pas dyrene og lav varer til ordrerne. Tjen mønter og lås nye marker, dyr og maskiner op.",
            Billeder("gaard", 3), IsNew: true),
        new("/spil/aos/", "Age of Stjær",
            "Byg en by med arbejdere, huse og borge, og forsvar den mod trolde og drager. Børnene kan også tegne deres egne baner og dele dem.",
            Billeder("aos", 3)),
        new("/spil/tog/", "Tog",
            "Læg skinner og veje, byg stationer og byer, og se togene køre gennem landskabet med dyr og både. En sandkasse uden mål.",
            Billeder("tog", 3)),
        new("/spil/borg/", "Borgvogterne",
            "Det første store spil: saml træ og guld, byg din borg og forsvar den mod fjenderne.",
            Billeder("borg", 2)),
        new("/spil/kirken/", "Klokkeringeren",
            "Klokkerne spiller et mønster, og barnet spiller det efter. Et lys tændes for hver runde.",
            Billeder("kirken", 1)),
        new("/spil/soeen/", "Fiskeren",
            "Fang med krogen og sortér fangsten: fisk i spanden og skrald i skraldespanden.",
            Billeder("soeen", 1)),
        new("/spil/skolen/", "Regnehelten",
            "Tavlen viser en regneopgave. Læg det rigtige antal æbler i kurven.",
            Billeder("skolen", 1)),
        new("/spil/brugsen/", "Indkøbsturen",
            "Sedlen viser, hvad der skal købes. Læg varerne i vognen og gå til kassen.",
            Billeder("brugsen", 1)),
        new("/spil/tavernaen/", "Saftbaren",
            "Gæsten ønsker en farve. Bland saft fra to flasker, så farven passer.",
            Billeder("tavernaen", 1)),
        new("/spil/hallen/", "Trampolinspring",
            "Tryk lige når gymnasten lander på trampolinen, så hopper hun højere og højere.",
            Billeder("hallen", 1)),
        new("/spil/boernehaven/", "Hulebyggeren",
            "Træk brikkerne op på pladsen med samme form og byg en hule.",
            Billeder("boernehaven", 1)),
        new("/spil/bakkegaarden/", "Pixelmaleren",
            "Mal felterne, så billedet ligner det på den store skærm.",
            Billeder("bakkegaarden", 1)),
    ];

    /// <summary>
    /// Spillene til oversigten: nyheder først, derefter katalogets rækkefølge, til sidst spil fra kortet uden linje i kataloget.
    /// </summary>
    public static IReadOnlyList<GameInfo> ForOverview(IEnumerable<GameLink> onMap, IReadOnlyList<GameInfo>? catalog = null)
    {
        catalog ??= All;
        var links = onMap.ToList();
        var known = catalog
            .Select((info, index) => (info, index, link: links.FirstOrDefault(l => SameUrl(l.Url, info.Url))))
            .Where(x => x.link is not null)
            .OrderByDescending(x => x.info.IsNew)
            .ThenBy(x => x.index)
            .Select(x => x.info with { Url = x.link!.Url });
        var unknown = links
            .Where(l => !catalog.Any(info => SameUrl(l.Url, info.Url)))
            .Select(l => new GameInfo(l.Url, l.Name, "", []));
        return [.. known, .. unknown];
    }

    private static bool SameUrl(string a, string b) =>
        string.Equals(a.TrimEnd('/'), b.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    private static string[] Billeder(string navn, int antal) =>
        [.. Enumerable.Range(1, antal).Select(i => $"/img/spil/{navn}-{i}.jpg")];
}
