namespace Stjaerspil.Portal.Web.FrontPage;

/// <summary>Et spil på siden "Alle spil": titel, kort beskrivelse til den voksne og skærmbilleder.</summary>
/// <param name="Url">Samme sti som spillets FrontPage__Games__N__Url, fx "/spil/gaard/".</param>
/// <param name="Images">Stier under wwwroot, fx "/img/spil/gaard-1.jpg". Flere billeder giver en karrusel.</param>
/// <param name="IsNew">Vises øverst med mærket "Nyhed".</param>
public sealed record GameInfo(string Url, string Title, string Description, IReadOnlyList<string> Images, bool IsNew = false)
{
    /// <summary>Spillets navn i adresser, fx "gaard" for "/spil/gaard/". Siden om spillet er /alle-spil/{Slug}.</summary>
    public string Slug => Url.TrimEnd('/').Split('/')[^1].ToLowerInvariant();
}

/// <summary>Et stykke musik fra spillet, som kan afspilles på spillets side. Filen ligger i wwwroot/musik/{spil}/.</summary>
public sealed record MusicTrack(string File, string Title, string By, string License, string? Source = null);

/// <summary>
/// Teksterne og billederne til "Alle spil". Kun spil, der også står i konfigurationen (er på kortet), vises,
/// så et spil forsvinder fra oversigten, når det tages af kortet. Et spil på kortet uden en linje her vises med sit navn alene.
/// </summary>
public static class GameCatalog
{
    public static readonly IReadOnlyList<GameInfo> All =
    [
        new("/spil/hole/", "Hullet",
            "Styr et sort hul rundt i Stjær By, på Landet, på Pirat-øen og i Dino-dalen. Slug ting, dyr og huse, voks dig stor og vind pokaler.",
            Billeder("hole", 4), IsNew: true),
        new("/spil/dj/", "DJ Stjær",
            "Leg DJ: otte store puder tænder og slukker trommer, bas, guitar og flere. Det lyder altid godt, og dyrene danser med. Nu med disco og jungle.",
            Billeder("dj", 3), IsNew: true),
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

    /// <summary>Musikken i hvert spil (nøgle: <see cref="GameInfo.Slug"/>), i den rækkefølge spillet spiller den.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<MusicTrack>> Music = new Dictionary<string, IReadOnlyList<MusicTrack>>
    {
        ["gaard"] =
        [
            new("gaarden.mp3", "Gården (fele og guitar)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("byen.mp3", "Town Theme RPG", "cynicmusic", "CC0", "https://opengameart.org/content/town-theme-rpg"),
            new("boernemarch.mp3", "Children's March Theme", "cleytonkauffman", "CC0", "https://opengameart.org/content/childrens-march-theme"),
            new("fanfare.mp3", "Fanfare ved nyt niveau (banjo og fele)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("lirekasse.mp3", "Lirekassemandens cirkuspolka", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("dyrskue.mp3", "Dyrskuet (lille hornorkester)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("damper.mp3", "Skovlhjulsdamperen sejler (tuba og kalliope)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("floejt.mp3", "Damperens fløjt", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("fundet.mp3", "Et sjældent dyr i albummet (spilledåse)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        ["aos"] =
        [
            new("den-smukke-skov.mp3", "Beautiful Forest [Orchestra]", "nene", "CC0", "https://opengameart.org/content/beautiful-forest-orchestra"),
            new("riget.mp3", "Riget (harpe, lut, fløjte og horn)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("paa-opdagelse.mp3", "Medieval: Exploration", "RandomMind", "CC0", "https://opengameart.org/content/medieval-exploration"),
            new("haeren.mp3", "Hæren (march med trommer og horn)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        ["hole"] =
        [
            new("by-a.mp3", "Bane 1, Stjær By: arcade A", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("by-c.mp3", "Bane 1, Stjær By: arcade C", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("by-e.mp3", "Bane 1, Stjær By: arcade E", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("land-b.mp3", "Bane 2, Landet: banjo og arcade B", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("land-d.mp3", "Bane 2, Landet: banjo og arcade D", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("land-e.mp3", "Bane 2, Landet: banjo og arcade E", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("pirat-c.mp3", "Bane 3, Pirat-øen: pirat C", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("pirat-e.mp3", "Bane 3, Pirat-øen: pirat E", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("dino-a.mp3", "Bane 4, Dino-dalen: orkester A", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("dino-b.mp3", "Bane 4, Dino-dalen: orkester B", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("dino-d.mp3", "Bane 4, Dino-dalen: orkester D", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("dino-e.mp3", "Bane 4, Dino-dalen: orkester E", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("pokal.mp3", "Pokalen efter runden (cirkusfanfare)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        // DJ Stjær: de otte spor i temaet disco, først alle sammen og så ét ad gangen (hver løkke to gange).
        ["dj"] =
        [
            new("disco-alle.mp3", "Disco: alle otte spor på én gang", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("disco-trommer.mp3", "Disco: trommer", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("disco-perc.mp3", "Disco: percussion (congas, tamburin og klap)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("disco-bas.mp3", "Disco: bas", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("disco-guitar.mp3", "Disco: guitar", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("disco-klaver.mp3", "Disco: el-klaver", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("disco-strygere.mp3", "Disco: strygere", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("disco-blaes.mp3", "Disco: blæsere", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("disco-synth.mp3", "Disco: synth", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-alle.mp3", "Jungle: alle otte spor på én gang", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-trommer.mp3", "Jungle: trommer", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-perc.mp3", "Jungle: rasler, bongo og claves", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-bas.mp3", "Jungle: bas", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-marimba.mp3", "Jungle: marimba", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-kalimba.mp3", "Jungle: kalimba", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-floejte.mp3", "Jungle: panfløjte", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-guitar.mp3", "Jungle: guitar", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jungle-staal.mp3", "Jungle: ståltrommer", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        ["tog"] =
        [
            new("boernemarch.mp3", "Children's March Theme", "cleytonkauffman", "CC0", "https://opengameart.org/content/childrens-march-theme"),
            new("regnbuetog.mp3", "The Rainbow Train", "Spring Spring", "CC0", "https://opengameart.org/content/the-rainbow-train"),
            new("byen.mp3", "Town Theme RPG", "cynicmusic", "CC0", "https://opengameart.org/content/town-theme-rpg"),
        ],
    };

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
