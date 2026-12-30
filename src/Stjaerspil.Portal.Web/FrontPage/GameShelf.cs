namespace Stjaerspil.Portal.Web.FrontPage;

/// <summary>En slags spil på den nye forside: egen farve (css/forside-v3.css) og egen knap.</summary>
public sealed record GameKind(string Id, string Name);

/// <summary>Et spil på et kort. <paramref name="Mark"/> er mærket på billedet, når kortet har flere spil, fx "II".</summary>
/// <param name="Icon">Navnet på billedet i wwwroot/img/forside, lavet af tools/forside. Null, når spillet ikke har fået et endnu.</param>
public sealed record GameCardPart(string Url, string Title, string? Icon, string? Mark = null);

/// <summary>Et kort på den nye forside: ét spil, eller flere der hører sammen, fx Age of Stjær I og II.</summary>
public sealed record GameCard(string Kind, string Title, IReadOnlyList<GameCardPart> Parts, bool IsNew, string? FallbackImage = null)
{
    public bool IsFamily => Parts.Count > 1;

    /// <summary>Et kort med flere spil fylder to pladser, så hvert spil stadig er stort nok til en finger.</summary>
    public int Slots => IsFamily ? 2 : 1;
}

/// <summary>Kortene af én slags. <paramref name="OnFront"/> er dem, der er plads til på forsiden; resten ses, når man trykker på slagsen.</summary>
public sealed record GameRow(GameKind Kind, IReadOnlyList<GameCard> OnFront, IReadOnlyList<GameCard> More)
{
    public int Slots => OnFront.Concat(More).Sum(c => c.Slots);
}

/// <summary>
/// Den nye forside (/forside-v3): spillene fra konfigurationen, delt i fem slags. De små spil er ikke med.
/// Et nyt spil sættes ind her med slags og billede. Mangler det, kommer det med alligevel, sidst under "Leg".
/// </summary>
public static class GameShelf
{
    /// <summary>Pladser pr. slags på forsiden.</summary>
    public const int SlotsPerKind = 3;

    private const string Fallback = "leg";

    public static readonly IReadOnlyList<GameKind> Kinds =
        [new("byg", "Byg"), new("koer", "Kør"), new("dyr", "Dyr"), new("taenk", "Tænk"), new("leg", "Leg")];

    /// <summary>Kortene i den rækkefølge, de vises: de vigtigste først i hver slags.</summary>
    private static readonly IReadOnlyList<GameCard> Cards =
    [
        new("byg", "Age of Stjær",
            [new("/spil/aoe1/", "Age of Stjær I", "aoe1", "I"), new("/spil/aoe2/", "Age of Stjær II", "aoe2", "II")], IsNew: false),
        Single("byg", "/spil/mine/", "Stjær Mine", "mine", isNew: true),
        Single("byg", "/spil/tivoli/", "Stjær Tivoli", "tivoli", isNew: true),
        Single("byg", "/spil/fabrikken/", "Fabrikken", "fabrik"),
        Single("koer", "/spil/tog/", "Tog", "tog"),
        Single("koer", "/spil/expressen/", "Expressen", "expressen"),
        Single("koer", "/spil/grand-prix/", "Grand Prix", "grandprix"),
        Single("dyr", "/spil/bondegaarden/", "Bondegården", "gaard"),
        Single("dyr", "/spil/dinokamp/", "Dinokamp", "dinokamp", isNew: true),
        Single("dyr", "/spil/dyrefrisoeren/", "Dyrefrisøren", "frisoer", isNew: true),
        Single("dyr", "/spil/vovsen-bella/", "Vovsen Bella", "bella"),
        Single("dyr", "/spil/ormen/", "Ormen", "orm"),
        Single("taenk", "/spil/braetspil/", "Brætspil", "braetspil"),
        Single("taenk", "/spil/hovedbrud/", "Hovedbrud", "hovedbrud", isNew: true),
        Single("taenk", "/spil/ryd-op/", "Rydder Op", "rydop", isNew: true),
        Single("leg", "/spil/dinomuseet/", "Dinomuseet", "museum", isNew: true),
        Single("leg", "/spil/pizza/", "Pizza", "pizza", isNew: true),
        Single("leg", "/spil/dj/", "DJ Stjær", "dj"),
        Single("leg", "/spil/hullet/", "Hullet", "hullet"),
    ];

    /// <summary>Alle billeder, hylden bruger.</summary>
    public static IEnumerable<string> Icons => Cards.SelectMany(c => c.Parts).Select(p => p.Icon!);

    /// <summary>Billedet til et spil, eller null, når det ikke har fået et endnu.</summary>
    public static string? IconFor(string url) => Cards.SelectMany(c => c.Parts).FirstOrDefault(p => GameCatalog.SameUrl(p.Url, url))?.Icon;

    public static GameKind? Find(string? kind) => Kinds.FirstOrDefault(k => k.Id == kind);

    /// <summary>De fem slags med de spil, der er udgivet (står i konfigurationen).</summary>
    public static IReadOnlyList<GameRow> Rows(IReadOnlyList<GameLink> published)
    {
        var known = Cards.Select(card => OnlyPublished(card, published)).OfType<GameCard>();
        var unknown = GameCatalog.ForOverview(published)
            .Where(info => !info.IsMini && !Cards.SelectMany(c => c.Parts).Any(p => GameCatalog.SameUrl(p.Url, info.Url)))
            .Select(info => new GameCard(Fallback, info.Title, [new(info.Url, info.Title, null)], IsNew: true, info.Images.FirstOrDefault()));
        var byKind = known.Concat(unknown).ToLookup(c => c.Kind);
        return [.. Kinds.Select(kind => Split(kind, [.. byKind[kind.Id]]))];
    }

    private static GameCard? OnlyPublished(GameCard card, IReadOnlyList<GameLink> published)
    {
        var parts = card.Parts
            .Select(part => published.FirstOrDefault(l => GameCatalog.SameUrl(l.Url, part.Url)) is { } link ? part with { Url = link.Url } : null)
            .OfType<GameCardPart>().ToList();
        return parts.Count switch
        {
            0 => null,
            // Er kun ét af spillene i familien udgivet, er det et almindeligt kort med spillets eget navn.
            1 when card.IsFamily => card with { Title = parts[0].Title, Parts = parts },
            _ => card with { Title = card.IsFamily ? $"{card.Title} {string.Join(" og ", parts.Select(p => p.Mark))}" : card.Title, Parts = parts },
        };
    }

    private static GameRow Split(GameKind kind, IReadOnlyList<GameCard> cards)
    {
        var front = new List<GameCard>();
        var more = new List<GameCard>();
        foreach (var card in cards)
            (more.Count == 0 && front.Sum(c => c.Slots) + card.Slots <= SlotsPerKind ? front : more).Add(card);
        return new GameRow(kind, front, more);
    }

    private static GameCard Single(string kind, string url, string title, string icon, bool isNew = false) =>
        new(kind, title, [new(url, title, icon)], isNew);
}
