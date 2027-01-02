using Stjaerspil.Portal.Web.Developer;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.UnitTests;

public class GameCatalogTests
{
    private static GameLink Link(string url, string name = "Spil") => new() { Place = "kirken", Name = name, Url = url };

    [Fact]
    public void Only_games_on_the_map_are_shown_and_the_newest_come_first()
    {
        var games = GameCatalog.ForOverview([Link("/spil/mini/klokkeringeren/"), Link("/spil/tog/"), Link("/spil/bondegaarden/")]);

        Assert.Equal(["Bondegården", "Tog", "Klokkeringeren"], games.Select(g => g.Title));
        Assert.True(games[0].IsNew);
        Assert.All(games, g => Assert.NotEmpty(g.Images));
    }

    [Fact]
    public void A_game_without_a_catalog_line_is_shown_with_its_name_last()
    {
        var games = GameCatalog.ForOverview([Link("/spil/nyt/", "Nyt spil"), Link("/spil/tog")]);

        Assert.Collection(games,
            g => { Assert.Equal("Tog", g.Title); Assert.Equal("/spil/tog", g.Url); },
            g => { Assert.Equal("Nyt spil", g.Title); Assert.Equal("/spil/nyt/", g.Url); Assert.Empty(g.Images); Assert.Empty(g.Description); });
    }

    [Fact]
    public void Mini_games_share_one_card_with_a_picture_from_each()
    {
        var games = GameCatalog.ForOverview([.. GameCatalog.All.Select(g => Link(g.Url))]);

        var cards = GameCatalog.GroupMiniGames(games);

        var minis = games.Where(g => g.IsMini).ToList();
        Assert.Equal(8, minis.Count);
        Assert.Equal(games.Count - 7, cards.Count);
        Assert.DoesNotContain(cards, g => g.IsMini);
        var group = Assert.Single(cards, g => g.IsGroup);
        // Kortet står, hvor det nyeste af dem ville stå.
        Assert.Equal("Age Of Stjær 2", cards[cards.ToList().IndexOf(group) - 1].Title);
        Assert.Equal("Minispil", group.Title);
        Assert.Equal("/alle-spil/mini", group.Url);
        Assert.Equal(minis.Select(g => g.Images[0]), group.Images);
        Assert.All(minis, g => Assert.Contains(g.Title, group.Description));
        Assert.InRange(group.Description.Length, 1, 200);
    }

    [Fact]
    public void A_single_mini_game_keeps_its_own_card()
    {
        var games = GameCatalog.ForOverview([Link("/spil/tog/"), Link("/spil/mini/fiskeren/")]);

        Assert.Equal(["Tog", "Fiskeren"], GameCatalog.GroupMiniGames(games).Select(g => g.Title));
    }

    [Fact]
    public void Without_games_on_the_map_the_overview_is_empty() =>
        Assert.Empty(GameCatalog.ForOverview([]));

    [Fact]
    public void Every_image_in_the_catalog_exists()
    {
        var wwwroot = Path.Combine(FindRepoRoot(), "src", "Stjaerspil.Portal.Web", "wwwroot");
        foreach (var image in GameCatalog.All.Concat(GameCatalog.Upcoming).SelectMany(g => g.Images))
            Assert.True(File.Exists(Path.Combine(wwwroot, image.TrimStart('/'))), $"Billedet mangler: {image}");
    }

    [Fact]
    public void Urls_are_unique_and_titles_short()
    {
        var all = GameCatalog.All.Concat(GameCatalog.Upcoming).ToList();
        Assert.Equal(all.Count, all.Select(g => g.Url).Distinct().Count());
        Assert.All(all, g => Assert.InRange(g.Title.Length, 1, FrontPageGames.MaxNameLength));
        Assert.All(all, g => Assert.InRange(g.Description.Length, 1, 200));
    }

    [Fact]
    public void The_overview_follows_the_release_date_across_both_lists()
    {
        var games = GameCatalog.ForOverview([Link("/spil/ormen/"), Link("/spil/ryd-op/"), Link("/spil/aoe1/"), Link("/spil/dyrefrisoeren/"), Link("/spil/tog/"), Link("/spil/expressen/")]);

        Assert.Equal(["Dyrefrisøren", "Stjær Rydder Op", "Stjær Expressen", "Ormen", "Tog", "Age Of Stjær 1"], games.Select(g => g.Title));
    }

    [Fact]
    public void A_game_just_put_on_the_map_is_first_until_it_gets_a_date()
    {
        var games = GameCatalog.ForOverview([Link("/spil/a/"), Link("/spil/b/")],
            [new("/spil/a/", "A", "", []) { Released = new(2026, 12, 29) }, new("/spil/b/", "B", "", [])]);

        Assert.Equal(["B", "A"], games.Select(g => g.Title));
    }

    [Fact]
    public void Every_game_with_a_page_has_a_release_date() =>
        Assert.All(GameCatalog.All, g => Assert.NotNull(g.Released));

    [Fact]
    public void Upcoming_games_leave_the_section_when_they_are_on_the_map()
    {
        var released = GameCatalog.Upcoming.Where(g => g.Released is not null).Select(g => Link(g.Url)).ToList();

        Assert.Equal(["Stak op!", "Tryllekridtet", "Stjær Flipper", "Dyrehospitalet", "Forskermuseet", "Monster", "Skyriget", "Stjær Rundt"], GameCatalog.ForUpcoming(released, DeveloperGames.All).Select(g => g.Title));
        Assert.DoesNotContain(GameCatalog.ForUpcoming([.. released, Link("/spil/stak-op")], DeveloperGames.All), g => g.Title == "Stak op!");
        Assert.All(GameCatalog.Upcoming, g => Assert.NotEqual(GameStatus.Ready, g.Status));
    }

    [Fact]
    public void A_game_under_development_without_a_catalog_line_can_still_be_tried()
    {
        var games = GameCatalog.ForUpcoming([], [Link("/spil/helt-nyt/", "Helt nyt")]);

        var game = Assert.Single(games, g => g.Url == "/spil/helt-nyt/");
        Assert.Equal(("Helt nyt", GameStatus.CanTry), (game.Title, game.Status));
        Assert.Equal(GameStatus.ComingSoon, games[^1].Status);
    }

    /// <summary>Ellers sender spillet point fra developer mode, og det mangler på kortet.</summary>
    [Fact]
    public void Every_unreleased_game_that_can_be_tried_is_in_developer_mode() =>
        Assert.All(GameCatalog.Upcoming.Where(g => g is { Released: null, Status: GameStatus.CanTry, IsInsideAnother: false }),
            g => Assert.Contains(DeveloperGames.All, d => d.Url == g.Url));

    [Fact]
    public void An_upcoming_game_on_the_map_moves_to_the_overview_with_its_text_and_credit()
    {
        var games = GameCatalog.ForOverview([Link("/spil/mini/klokkeringeren/"), Link("/spil/grand-prix/"), Link("/spil/fabrikken")]);

        Assert.Equal(["Stjær Grand Prix", "Stjærfabrikken", "Klokkeringeren"], games.Select(g => g.Title));
        Assert.All(games.Take(2), g =>
        {
            Assert.True(g.IsNew);
            Assert.Equal(GameStatus.Ready, g.Status);
            Assert.NotEmpty(g.Images);
            Assert.NotEmpty(g.Description);
            Assert.NotNull(g.InspiredBy);
        });
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Stjaerspil.Portal.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Fandt ikke repoets rod");
    }
}

public class GamePageTests
{
    [Fact]
    public void Every_game_in_the_catalog_has_a_page() =>
        Assert.All(GameCatalog.All, g => Assert.True(Stjaerspil.Portal.Web.Pages.AlleSpil.SpilModel.HasPage(g), $"Siden mangler: {g.Id}"));

    [Fact]
    public void Music_files_exist_and_belong_to_a_game()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Stjaerspil.Portal.slnx"))) dir = dir.Parent;
        var musik = Path.Combine(dir!.FullName, "src", "Stjaerspil.Portal.Web", "wwwroot", "musik");
        foreach (var (id, tracks) in GameCatalog.Music)
        {
            Assert.Contains(GameCatalog.All.Concat(GameCatalog.Upcoming), g => g.Id == id);
            foreach (var t in tracks) Assert.True(File.Exists(Path.Combine(musik, id, t.File)), $"Musikken mangler: {id}/{t.File}");
        }
    }

    [Theory]
    [InlineData("/spil/gaard/", "gaard")]
    [InlineData("/spil/tog", "tog")]
    [InlineData("/spil/mini/fiskeren/", "mini/fiskeren")]
    public void Slug_is_the_url_after_spil(string url, string slug) =>
        Assert.Equal(slug, new GameInfo(url, "x", "y", []).Slug);

    [Theory]
    [InlineData("/spil/gaard/", null, "gaard")]
    [InlineData("/spil/ormen/", "orm", "orm")]
    [InlineData("/spil/mini/fiskeren/", "soeen", "soeen")]
    public void Id_stays_the_same_when_the_url_changes(string url, string? id, string expected)
    {
        var game = new GameInfo(url, "x", "y", []);
        if (id is not null) game = game with { Id = id };
        Assert.Equal(expected, game.Id);
    }

    [Fact]
    public void Ids_are_unique() =>
        Assert.Distinct(GameCatalog.All.Concat(GameCatalog.Upcoming).Select(g => g.Id));
}
