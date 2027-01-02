namespace Stjaerspil.Portal.Web.FrontPage;

/// <summary>Et spil på siden "Alle spil": titel, kort beskrivelse til den voksne og skærmbilleder.</summary>
/// <param name="Url">Samme sti som spillets FrontPage__Games__N__Url, fx "/spil/gaard/".</param>
/// <param name="Images">Stier under wwwroot, fx "/img/spil/gaard-1.jpg". Flere billeder giver en karrusel.</param>
/// <param name="IsNew">Vises med mærket "Nyhed". Rækkefølgen følger <see cref="Released"/>.</param>
/// <param name="Status">Styrer kortets knap: Spil, Prøv eller mærket "Kommer snart" uden link.</param>
/// <param name="InspiredBy">Det originale spil og hvem der har lavet det. Krediteres på spillets side og på kortet, når spillet ikke har en side endnu.</param>
public sealed record GameInfo(
    string Url, string Title, string Description, IReadOnlyList<string> Images, bool IsNew = false, GameStatus Status = GameStatus.Ready,
    string? InspiredBy = null)
{
    /// <summary>Spillets navn i adresser, fx "tog" for "/spil/tog/" og "mini/fiskeren" for "/spil/mini/fiskeren/". Siden om spillet er /alle-spil/{Slug}.</summary>
    public string Slug
    {
        get
        {
            var path = Url.Trim('/').ToLowerInvariant();
            return path.StartsWith("spil/", StringComparison.Ordinal) ? path["spil/".Length..] : path.Split('/')[^1];
        }
    }

    /// <summary>
    /// Spillets faste navn, som gemte data, teksten i Content/spil og musikken hører til. Det ændres aldrig, heller ikke når
    /// spillet får en ny adresse (så sættes det her, fx "orm" for "/spil/ormen/"). Udeladt: sidste del af adressen.
    /// </summary>
    public string Id { get => field ?? Slug.Split('/')[^1]; init; }

    /// <summary>Et af de små spil under /spil/mini/. De står i ét fælles kort på "Alle spil", se <see cref="GameCatalog.GroupMiniGames"/>.</summary>
    public bool IsMini => Slug.StartsWith("mini/", StringComparison.Ordinal);

    /// <summary>
    /// Den dag spillet blev udgivet (kom på bykortet). "Alle spil" viser det nyeste først. Udeladt: under udvikling, eller lige sat på
    /// kortet, og så står det øverst.
    /// </summary>
    public DateOnly? Released { get; init; }

    /// <summary>Den, der har fået idéen, når det ikke er et andet spil, fra <see cref="GameLink.IdeaBy"/>. Vises på kortet og på spillets side.</summary>
    public string? IdeaBy { get; init; }

    /// <summary>Tegningen, spillet er lavet efter. Vises på spillets side sammen med <see cref="IdeaBy"/>.</summary>
    public string? IdeaDrawing { get; init; }

    /// <summary>Et spil inde i et spil, der allerede er udgivet, fx "/spil/braetspil/?proev=spillet". Det har ikke sin egen plads på kortet eller sin egen statistik.</summary>
    public bool IsInsideAnother => Url.Contains('?');

    /// <summary>Kortet er en samling af spil, og <see cref="Url"/> er siden med dem og ikke et spil.</summary>
    public bool IsGroup { get; init; }
}

public enum GameStatus
{
    /// <summary>Færdigt og på kortet.</summary>
    Ready,
    /// <summary>Under arbejde, men kan prøves.</summary>
    CanTry,
    /// <summary>Kan ikke spilles endnu, så kortet linker ikke til spillet.</summary>
    ComingSoon,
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
        new("/spil/eventyr/", "Eventyret",
            "Gå på eventyr med den lille troldmand og uglen. Kast ildkugler, tænd ildfade, og jag skeletkongen på flugt. Tre baner: lanternen i skoven, ugleungerne i hulen og solstenen på snebjerget.",
            Billeder("adventure", 5), IsNew: true, InspiredBy: "stemningen i Hearthlight") { Id = "adventure", Released = new(2026, 12, 31) },
        new("/spil/dinomuseet/", "Dinomuseet",
            "Køb billet hos den sjove mand, og gå rundt mellem skeletter og fakler. Gå helt tæt på, og se, hvad der skete, da dinoerne levede. Og find de seks knogler, som kæmpen i den store hal mangler.",
            Billeder("museum", 9), IsNew: true) { Id = "dino-museum", Released = new(2026, 12, 30) },
        new("/spil/tivoli/", "Stjær Tivoli",
            "Tegn din egen rutsjebane med fingeren, og kør selv med på forsædet. Træk bakkerne op, sæt loop, skrue, tunnel og vand på, og tænd aftenlyset. Gem banerne, og del dem med andre.",
            Billeder("coaster", 5), IsNew: true, InspiredBy: "RollerCoaster Tycoon af Chris Sawyer") { Id = "coaster", Released = new(2026, 12, 30) },
        new("/spil/mine/", "Stjær Mine",
            "Grav efter fund dybt under Stjær. Muldvarpe graver videre, elevatoren kører op, og mønterne giver bedre værktøj. Fem steder: Stjær, Nordpolen, pyramiderne, Månen og havbunden.",
            Billeder("deep", 5), IsNew: true, InspiredBy: "Idle Miner Tycoon fra Kolibri Games") { Id = "deep", Released = new(2026, 12, 29) },
        new("/spil/dyrefrisoeren/", "Dyrefrisøren",
            "Dyrene viser, hvordan de vil se ud. Vask, føn, klip og farv pelsen, og giv dem hat og briller på. Tjen mønter til butikken. Syv dyr, og hver fjerde kunde er frit valg.",
            Billeder("pet-salon", 7), IsNew: true, InspiredBy: "Toca Hair Salon fra Toca Boca") { Id = "pet-salon", Released = new(2026, 12, 29) },
        // Hvem der har tegnet, står kun i miljøvariablen FrontPage__Games__<n>__IdeaBy: repoet er offentligt
        new("/spil/dinokamp/", "Dinokamp",
            "Vær en dino, og find de andre dinoer. Den stærkeste vinder altid, så hvem tør du kæmpe mod? Med flyveøgler, vulkanudbrud og dinoernes rigtige navne.",
            Billeder("dinos", 5), IsNew: true) { Id = "dinos", IdeaDrawing = "/img/spil/dinos-tegning.jpg", Released = new(2026, 12, 29) },
        new("/spil/ormen/", "Ormen",
            "Styr din orm rundt på banen, spis slik og voks dig lang. Fire eliksirer giver fart, skarpe sving, magnet og dobbelt slik. Pas på muren og de andre orme.",
            Billeder("orm", 3), IsNew: true, InspiredBy: "Wormate.io af Oleksandr Godoba") { Id = "orm", Released = new(2026, 12, 18) },
        new("/spil/dj/", "DJ Stjær",
            "Leg DJ: otte store puder tænder og slukker trommer, bas, guitar og flere. Det lyder altid godt, og dyrene danser med. Nu med disco, jungle og rock.",
            Billeder("dj", 4), IsNew: true) { Released = new(2026, 12, 17) },
        new("/spil/hullet/", "Hullet",
            "Styr et sort hul gennem ni baner: Stjær By, Landet, Pirat-øen, Dino-dalen, Juleland, Under havet, Månen, Slikland og Tivoli. Slug ting, dyr og huse, voks dig stor og vind pokaler.",
            Billeder("hole", 9), IsNew: true, InspiredBy: "Hole.io fra Voodoo") { Id = "hole", Released = new(2026, 12, 17) },
        new("/spil/bondegaarden/", "Bondegården",
            "Så og høst på din egen gård, pas dyrene og lav varer til ordrerne. Tjen mønter og lås nye marker, dyr og maskiner op, og byg landsbyen større.",
            Billeder("gaard", 4), IsNew: true, InspiredBy: "Hay Day fra Supercell og FarmVille fra Zynga") { Id = "gaard", Released = new(2026, 12, 10) },
        new("/spil/tog/", "Tog",
            "Læg skinner og veje, byg stationer og byer, og se togene køre gennem landskabet med dyr og både. En sandkasse uden mål.",
            Billeder("tog", 3)) { Released = new(2026, 12, 2) },
        new("/spil/aoe2/", "Age Of Stjær 2",
            "Byg en by med arbejdere, huse og borge, og forsvar den mod trolde og drager. Børnene kan også tegne deres egne baner og dele dem.",
            Billeder("aos", 3), InspiredBy: "Age of Empires fra Ensemble Studios og Microsoft") { Id = "aos", Released = new(2026, 12, 1) },
        new("/spil/aoe1/", "Age Of Stjær 1",
            "Det første store spil: saml træ og guld, byg din borg og forsvar den mod fjenderne.",
            Billeder("borg", 2), InspiredBy: "Age of Empires fra Ensemble Studios og Microsoft") { Id = "borg", Released = new(2026, 11, 30) },
        new("/spil/mini/klokkeringeren/", "Klokkeringeren",
            "Klokkerne spiller et mønster, og barnet spiller det efter. Et lys tændes for hver runde.",
            Billeder("kirken", 1)) { Id = "kirken", Released = new(2026, 11, 30) },
        new("/spil/mini/fiskeren/", "Fiskeren",
            "Fang med krogen og sortér fangsten: fisk i spanden og skrald i skraldespanden.",
            Billeder("soeen", 1)) { Id = "soeen", Released = new(2026, 11, 30) },
        new("/spil/mini/regnehelten/", "Regnehelten",
            "Tavlen viser en regneopgave. Læg det rigtige antal æbler i kurven.",
            Billeder("skolen", 1)) { Id = "skolen", Released = new(2026, 11, 30) },
        new("/spil/mini/indkoebsturen/", "Indkøbsturen",
            "Sedlen viser, hvad der skal købes. Læg varerne i vognen og gå til kassen.",
            Billeder("brugsen", 1)) { Id = "brugsen", Released = new(2026, 11, 30) },
        new("/spil/mini/saftbaren/", "Saftbaren",
            "Gæsten ønsker en farve. Bland saft fra to flasker, så farven passer.",
            Billeder("tavernaen", 1)) { Id = "tavernaen", Released = new(2026, 12, 1) },
        new("/spil/mini/trampolinspring/", "Trampolinspring",
            "Tryk lige når gymnasten lander på trampolinen, så hopper hun højere og højere.",
            Billeder("hallen", 1)) { Id = "hallen", Released = new(2026, 12, 1) },
        new("/spil/mini/hulebyggeren/", "Hulebyggeren",
            "Træk brikkerne op på pladsen med samme form og byg en hule.",
            Billeder("boernehaven", 1)) { Id = "boernehaven", Released = new(2026, 12, 1) },
        new("/spil/mini/pixelmaleren/", "Pixelmaleren",
            "Mal felterne, så billedet ligner det på den store skærm.",
            Billeder("bakkegaarden", 1)) { Id = "bakkegaarden", Released = new(2026, 12, 1) },
    ];

    /// <summary>
    /// Spil uden egen side endnu. De, der ikke er på kortet, står i sektionen "Undervejs" nederst på "Alle spil", som kun ses i developer
    /// mode. Når et af dem kommer på kortet, flytter det selv op i oversigten som nyhed med samme tekst, billeder og kreditering.
    /// Sæt da <see cref="GameInfo.Released"/>. Alle spil, der arbejdes på, skal stå her (Martin 29/12-2026).
    /// </summary>
    public static readonly IReadOnlyList<GameInfo> Upcoming =
    [
        new("/spil/pizza/", "Stjær Pizza",
            "Dyrene siger, hvilken pizza de vil have. Læg fyldet på, bag den, skær den, og giv dem æsken. Tjen mønter til nyt fyld, et flottere pizzeria og et bud på scooter.",
            Billeder("pizza", 6), Status: GameStatus.CanTry, InspiredBy: "Good Pizza, Great Pizza fra TapBlaze og Papa's Pizzeria fra Flipline Studios") { Released = new(2026, 12, 29) },
        new("/spil/hovedbrud/", "Stjær Hovedbrud",
            "Seks slags hovedbrud: få bamsens bil ud, skub billedet på plads, find vej mellem figurerne, fyld rækker for kyllingerne, skub halmballer, og hæld saft på flasker. Med stjerner og top 100.",
            Billeder("hovedbrud", 8), Status: GameStatus.CanTry, InspiredBy: "Rush Hour, opfundet af Nob Yoshigahara i 1970'erne, det klassiske 15-spil fra 1870'erne, Flow Free fra Big Duck Games, Block Blast fra Hungry Studio, Sokoban, opfundet af Hiroyuki Imabayashi, og Water Sort Puzzle fra IEC Global") { Released = new(2026, 12, 29) },
        new("/spil/ryd-op/", "Stjær Rydder Op",
            "Dyrene har brug for hjælp til at rydde op. Læg tingene i de rigtige kurve, til der er pænt igen. 32 baner i børneværelse, køkken, værksted og stue. Ingen tid, og stemmen hjælper.",
            Billeder("ryd-op", 4), Status: GameStatus.CanTry, InspiredBy: "Tidy Room! fra Circle Games") { Released = new(2026, 12, 28) },
        new("/spil/braetspil/", "Stjær Brætspil",
            "Få fire eller fem på stribe, sænk skibe, find skatten, slå yatzy, eller spil kinaskak. Fjorten spil mod pindsvin (let), ræv (mellem), ulv (svær) eller ugle (meget svær), og de fleste også to sammen.",
            Billeder("braetspil", 7), Status: GameStatus.CanTry, InspiredBy: "Othello, også kendt som Hamlet, Connect Four fra Milton Bradley, Stratego fra Jumbo, L'Attaque af Hermance Edan, Battleship fra Milton Bradley, Yatzy, der på engelsk hedder Yahtzee og kommer fra Hasbro, Stern-Halma fra 1892, som bygger på Halma, det gamle japanske brætspil gomoku og det gamle brætspil mølle") { Released = new(2026, 12, 28) },
        new("/spil/vovsen-bella/", "Vovsen Bella",
            "Vær den frække hund Bella. Gø, så gartneren hopper, løb med hatten, og grav støvlen ned. Fire steder med fem drillerier hver, vist som billeder. Man kan ikke tabe.",
            Billeder("dog", 4), Status: GameStatus.CanTry, InspiredBy: "Untitled Goose Game fra House House") { Id = "dog", Released = new(2026, 12, 26) },
        new("/spil/grand-prix/", "Stjær Grand Prix",
            "Kør ræs på seks baner gennem Stjær. Skub bilen med fingeren, saml kasser, tag ramperne, og vind pokaler. Tegn også din egen bane, og del den.",
            Billeder("grandprix", 4), Status: GameStatus.CanTry, InspiredBy: "Mario Kart fra Nintendo og Micro Machines fra Codemasters") { Id = "grandprix", Released = new(2026, 12, 24) },
        new("/spil/fabrikken/", "Stjærfabrikken",
            "Byg din egen legetøjsfabrik. Tegn samlebånd med fingeren, sæt maskiner på, og lav biler, tog, bamser og raketter.",
            Billeder("factory", 2), Status: GameStatus.CanTry, InspiredBy: "Sandship fra Rockbite Games") { Id = "factory", Released = new(2026, 12, 24) },
        new("/spil/expressen/", "Stjær Expressen",
            "Kør damptoget med bamsen. Kobl vogne på, fyld dem med havregryn og mælk, skift spor, og spræng stenene væk fra skinnerne.",
            Billeder("expressen", 2), Status: GameStatus.CanTry, InspiredBy: "Guldkorn Expressen fra SilverRock Productions") { Released = new(2026, 12, 24) },
        // Id'et er fra den gamle Bank på!, som Stak op! har afløst: et id ændres aldrig
        new("/spil/stak-op/", "Stak op!",
            "Træk figuren rundt med fingeren. Hug brænde, fang fisk, steg dem over bålet, og bær høje stakke hen til de sultne gæster. Køb bedre redskaber og bærere, og find stedet, hvor det hober sig op.",
            Billeder("stak-op", 3), Status: GameStatus.CanTry, InspiredBy: "Burger Please! fra Supercent") { Id = "bank-paa" },
        new("/spil/tryllekridtet/", "Tryllekridtet",
            "Tegn med fingeren på et stort ark, og se din egen tegning blive levende. Bilen kører, fisken hopper i søen, og skyen vander blomsterne. Hver tegning gemmes i albummet.",
            Billeder("tryllekridtet", 3), Status: GameStatus.CanTry, InspiredBy: "Crayon Physics Deluxe fra Petri Purho og Quick, Draw! fra Google") { Id = "magic-crayon" },
        new("/spil/flipper/", "Stjær Flipper",
            "Et flipperspil som i gamle dage med fire borde. Fang dyrene på gården, knæk dinoæg ved vulkanen, saml perler til hvalen, og tænd lamperne i tivoli. Så er der fest med tre bolde på én gang.",
            Billeder("flipper", 4), Status: GameStatus.CanTry, InspiredBy: "Pinball Dreams fra Digital Illusions og 21st Century Entertainment") { Id = "pinball" },
        new("/spil/dyrehospitalet/", "Dyrehospitalet",
            "Dyrene fejler noget sjovt: snablen har slået knude, pletterne er faldet af, og katten siger som en hund. Find det rum, der hjælper, og byg hospitalet større.",
            Billeder("dyrehospitalet", 3), Status: GameStatus.CanTry, InspiredBy: "Theme Hospital fra Bullfrog") { Id = "animal-hospital" },
        new("/spil/forskermuseet/", "Forskermuseet",
            "Gå på museum hos store danske forskere. Find stjernebilledet med Tycho Brahe, se kometen suse forbi, og hør om guldnæsen. De andre forskere står klar ved deres døre.",
            Billeder("forskermuseet", 4), Status: GameStatus.CanTry) { Id = "science-museum" },
        new("/spil/monster/", "Monster",
            "Det er nat på kirkegården. Kast lyskugler efter skeletterne, saml lyset op, og tænd kirkens fem vinduer. Ring så med klokken, så solen står op.",
            Billeder("monster", 3), Status: GameStatus.CanTry),
        new("/spil/skyriget/", "Skyriget",
            "Byg din egen by på skyerne. Først gror der et træ, og så kommer der et hus. Jo større byen bliver, jo flere flytter ind: en flyvende hest, et skib og en hval.",
            Billeder("skyriget", 3), Status: GameStatus.CanTry, InspiredBy: "Townscaper af Oskar Stålberg") { Id = "world-builder" },
        new("/spil/matador/", "Stjær Rundt",
            "Et brætspil om Stjær. Slå med terningerne, kør rundt på pladen, og køb byens veje og steder. Alene eller sammen på samme skærm.",
            Billeder("rundt", 1), Status: GameStatus.ComingSoon, InspiredBy: "brætspillet Matador"),
    ];

    /// <summary>Musikken i hvert spil (nøgle: <see cref="GameInfo.Id"/>), i den rækkefølge spillet spiller den.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<MusicTrack>> Music = new Dictionary<string, IReadOnlyList<MusicTrack>>
    {
        ["gaard"] =
        [
            new("gaarden.mp3", "Gården (fele og guitar)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("byen.mp3", "Town Theme RPG", "cynicmusic", "CC0", "https://opengameart.org/content/town-theme-rpg"),
            new("boernemarch.mp3", "Children's March Theme", "cleytonkauffman", "CC0", "https://opengameart.org/content/childrens-march-theme"),
            new("marken.mp3", "Marken (banjo og guitar)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("engen.mp3", "Engen (harmonika og guitar)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("staldene.mp3", "Staldene (mundharmonika, guitar og kontrabas)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("aebletraeet.mp3", "Æbletræet (mandolin, guitar og fele)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("solnedgang.mp3", "Solnedgang (blokfløjte og nylonguitar)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("hoeloftet.mp3", "Høloftet (pizzicato og klarinet)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("dammen.mp3", "Dammen (klokkespil, guitar og cello)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("fanfare.mp3", "Fanfare ved nyt niveau (banjo og fele)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("landsby-1.mp3", "Landsbyen: harmonika og violin i gåtempo", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("landsby-2.mp3", "Landsbyen: vals for harmonika og pizzicato", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("landsby-3.mp3", "Landsbyen: violin, guitar og klokkespil", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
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
        ["orm"] =
        [
            new("orm-c.mp3", "Runden (boblende synthpop)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("orm-f.mp3", "Runden (hurtig synthpop)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("orm-g.mp3", "Runden (tyggegummi-pop)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("orm-h.mp3", "Runden (nuttet synthpop med klap)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("orm-l.mp3", "Runden (tropical house med marimba)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("orm-m.mp3", "Runden (electro swing)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("orm-n.mp3", "Runden (80'er-synthwave)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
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
            new("jul-a.mp3", "Bane 5, Juleland: jul A (chiptune og kaneklokker)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jul-c.mp3", "Bane 5, Juleland: jul C (swing-bigband)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("jul-d.mp3", "Bane 5, Juleland: jul D (spilledåse og strygere)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("hav-a.mp3", "Bane 6, Under havet: hav A (marimba og vibrafon)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("hav-c.mp3", "Bane 6, Under havet: hav C (harpe og strygere)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("hav-d.mp3", "Bane 6, Under havet: hav D (chiptune)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("maane-a.mp3", "Bane 7, Månen: måne A (analog synth)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("maane-d.mp3", "Bane 7, Månen: måne D (chiptune)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("maane-e.mp3", "Bane 7, Månen: måne E (synthwave)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("slik-a.mp3", "Bane 8, Slikland: slik A (synth og klokkespil)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("slik-c.mp3", "Bane 8, Slikland: slik C (pizzicato-vals)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("slik-d.mp3", "Bane 8, Slikland: slik D (chiptune)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("tivoli-c.mp3", "Bane 9, Tivoli: tivoli C (cirkusgalop)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("tivoli-d.mp3", "Bane 9, Tivoli: tivoli D (damporgel-synth)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("pokal.mp3", "Pokalen efter runden (cirkusfanfare)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        // DJ Stjær: de otte spor i hvert tema (disco, jungle, rock), først alle sammen og så ét ad gangen (hver løkke to gange).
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
            new("rock-alle.mp3", "Rock: alle otte spor på én gang", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("rock-trommer.mp3", "Rock: trommer", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("rock-perc.mp3", "Rock: tamburin, klap og koklokke", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("rock-bas.mp3", "Rock: bas", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("rock-guitar.mp3", "Rock: guitar", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("rock-solo.mp3", "Rock: guitarsolo", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("rock-orgel.mp3", "Rock: orgel", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("rock-klaver.mp3", "Rock: klaver", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("rock-sax.mp3", "Rock: saxofon", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        ["dino-museum"] =
        [
            new("celeste-og-fagot.mp3", "I museet (celeste og fagot)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("harpe-og-horn.mp3", "I dinoernes tid (harpe og horn)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("marimba-knogler.mp3", "Knoglernes gåtur (marimba)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("spilledaase-og-klarinet.mp3", "I rugestuen (spilledåse og klarinet)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("harpe-og-vibrafon.mp3", "I Havet (harpe og vibrafon)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        ["coaster"] =
        [
            new("karrusel.mp3", "Karrusellen (vals med karruselorgel og klokkespil)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("surf.mp3", "Surfrock (guitar, trommer og klap)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("ragtime.mp3", "Ragtime (klaver, tuba, klarinet og banjo)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        ["deep"] =
        [
            new("marimba.mp3", "Marimba og pizzicato", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("kalimba.mp3", "Kalimba og klarinet", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        ["pet-salon"] =
        [
            new("bossa-nova.mp3", "Bossa nova (guitar og vibrafon)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("retro-radio.mp3", "Retro radio (guitar og saxofon)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("fransk-cafe.mp3", "Fransk café (harmonika og violin)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
        ],
        ["grandprix"] =
        [
            new("surf.mp3", "Løbet (surfrock med guitar)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("ska.mp3", "Løbet (ska med orgel og blæsere)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
            new("chiptune.mp3", "Løbet (chiptune med trommer)", "Lavet til spillet med AI (Stable Audio)", "egen musik"),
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
        catalog ??= [.. All, .. Upcoming.Select(info => info with { Status = GameStatus.Ready, IsNew = true })];
        var links = onMap.ToList();
        var known = catalog
            .Select((info, index) => (info, index, link: links.FirstOrDefault(l => SameUrl(l.Url, info.Url))))
            .Where(x => x.link is not null)
            .OrderByDescending(x => x.info.Released ?? DateOnly.MaxValue)
            .ThenBy(x => x.index)
            .Select(x => x.info with { Url = x.link!.Url, IdeaBy = string.IsNullOrWhiteSpace(x.link.IdeaBy) ? null : x.link.IdeaBy.Trim() });
        var unknown = links
            .Where(l => !catalog.Any(info => SameUrl(l.Url, info.Url)))
            .Select(l => new GameInfo(l.Url, l.Name, "", []));
        return [.. known, .. unknown];
    }

    /// <summary>Siden med de små spil. Deres egne sider ligger under den, fx /alle-spil/mini/fiskeren.</summary>
    public const string MiniGamesUrl = "/alle-spil/mini";

    /// <summary>
    /// Samler de små spil i ét kort med det første billede fra hvert spil. Kortet står, hvor det første af dem stod.
    /// Er der kun ét lille spil, beholder det sit eget kort.
    /// </summary>
    public static IReadOnlyList<GameInfo> GroupMiniGames(IReadOnlyList<GameInfo> games)
    {
        var minis = games.Where(g => g.IsMini).ToList();
        if (minis.Count < 2) return games;
        var group = new GameInfo(MiniGamesUrl, "Minispil",
            $"{minis.Count} små spil samlet ét sted: {string.Join(", ", minis.SkipLast(1).Select(g => g.Title))} og {minis[^1].Title}.",
            [.. minis.SelectMany(g => g.Images.Take(1))]) { IsGroup = true };
        return [.. games.Where(g => !g.IsMini || g == minis[0]).Select(g => g.IsMini ? group : g)];
    }

    /// <summary>
    /// Spillene til "Undervejs": alle, der ikke er på kortet. Et spil fra <paramref name="underDevelopment"/> uden en linje i
    /// <see cref="Upcoming"/> kommer med alligevel med sit navn alene, så der altid er adgang til det herfra.
    /// </summary>
    public static IReadOnlyList<GameInfo> ForUpcoming(IEnumerable<GameLink> onMap, IEnumerable<GameLink> underDevelopment)
    {
        var links = onMap.ToList();
        var unknown = underDevelopment
            .Where(g => !Upcoming.Any(info => SameUrl(g.Url, info.Url)))
            .Select(g => new GameInfo(g.Url, g.Name, "", [], Status: GameStatus.CanTry));
        return [.. Upcoming.Concat(unknown)
            .Where(info => !links.Any(l => SameUrl(l.Url, info.Url)))
            .OrderBy(info => info.Status == GameStatus.ComingSoon)];
    }

    internal static bool SameUrl(string a, string b) =>
        string.Equals(a.TrimEnd('/'), b.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    private static string[] Billeder(string navn, int antal) =>
        [.. Enumerable.Range(1, antal).Select(i => $"/img/spil/{navn}-{i}.jpg")];
}
