using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.UnitTests;

public class GameShelfTests
{
    private static readonly string[] Published =
    [
        "/spil/aoe1/", "/spil/aoe2/", "/spil/fabrikken/", "/spil/tog/", "/spil/expressen/", "/spil/grand-prix/", "/spil/bondegaarden/", "/spil/vovsen-bella/",
        "/spil/ormen/", "/spil/braetspil/", "/spil/hovedbrud/", "/spil/ryd-op/", "/spil/pizza/", "/spil/dj/", "/spil/hullet/", "/spil/dinokamp/", "/spil/dyrefrisoeren/", "/spil/mine/", "/spil/tivoli/", "/spil/dinomuseet/", "/spil/mini/fiskeren/",
    ];

    private static IReadOnlyList<GameRow> Rows(params IEnumerable<string> urls) =>
        GameShelf.Rows([.. urls.Select(u => new GameLink { Place = "kirken", Name = $"Navn {u}", Url = u })]);

    [Fact]
    public void All_published_games_have_a_picture_and_fill_the_front()
    {
        var rows = Rows(Published);

        Assert.Equal(["byg", "koer", "dyr", "taenk", "leg"], rows.Select(r => r.Kind.Id));
        Assert.All(rows, r => { Assert.Equal(GameShelf.SlotsPerKind, r.OnFront.Sum(c => c.Slots)); Assert.All(r.OnFront.Concat(r.More).SelectMany(c => c.Parts), p => Assert.NotNull(p.Icon)); });
        // Dyrene er der flest af: de nyeste er på forsiden, og to ældre er bag knappen.
        Assert.Equal(["Bondegården", "Dinokamp", "Dyrefrisøren"], rows[2].OnFront.Select(c => c.Title));
        Assert.Equal(["Vovsen Bella", "Ormen"], rows[2].More.Select(c => c.Title));
        // Age of Stjær fylder to pladser, så Stjær Tivoli og Fabrikken er bag knappen.
        Assert.Equal(["Age of Stjær I og II", "Stjær Mine"], rows[0].OnFront.Select(c => c.Title));
        Assert.Equal(["Stjær Tivoli", "Fabrikken"], rows[0].More.Select(c => c.Title));
        Assert.Equal(["Dinomuseet", "Pizza", "DJ Stjær"], rows[4].OnFront.Select(c => c.Title));
        // Hvert spil er med én gang, og de små spil er ikke med.
        var urls = rows.SelectMany(r => r.OnFront.Concat(r.More)).SelectMany(c => c.Parts).Select(p => p.Url);
        Assert.Equal(Published.Where(u => !u.Contains("/mini/")).Order(), urls.Order());
    }

    [Fact]
    public void Age_of_Stjaer_is_one_card_with_two_games()
    {
        var card = Assert.Single(Rows("/spil/aoe1/", "/spil/aoe2/")[0].OnFront);

        Assert.True(card.IsFamily);
        Assert.Equal("Age of Stjær I og II", card.Title);
        Assert.Equal([("I", "/spil/aoe1/"), ("II", "/spil/aoe2/")], card.Parts.Select(p => (p.Mark!, p.Url)));
    }

    [Fact]
    public void A_family_with_one_published_game_is_an_ordinary_card()
    {
        var card = Assert.Single(Rows("/spil/aoe2")[0].OnFront);

        Assert.False(card.IsFamily);
        Assert.Equal(("Age of Stjær II", "/spil/aoe2"), (card.Title, card.Parts[0].Url));
    }

    [Fact]
    public void Unknown_games_are_kept_and_those_without_room_are_behind_the_kind()
    {
        var leg = Rows([.. Published, "/spil/nyt/", "/spil/andet/"])[^1];

        Assert.Equal(3, leg.OnFront.Count);
        Assert.Equal(["Hullet", "Navn /spil/nyt/", "Navn /spil/andet/"], leg.More.Select(c => c.Title));
        Assert.All(leg.More.Skip(1), c => Assert.Null(c.Parts[0].Icon));
    }

    [Fact]
    public void Without_games_the_kinds_are_empty() => Assert.All(Rows(), r => Assert.Equal(0, r.Slots));
}
