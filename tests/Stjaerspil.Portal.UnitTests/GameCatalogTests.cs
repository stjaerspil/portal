using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.UnitTests;

public class GameCatalogTests
{
    private static GameLink Link(string url, string name = "Spil") => new() { Place = "kirken", Name = name, Url = url };

    [Fact]
    public void Only_games_on_the_map_are_shown_and_news_come_first()
    {
        var games = GameCatalog.ForOverview([Link("/spil/kirken/"), Link("/spil/tog/"), Link("/spil/gaard/")]);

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
    public void Without_games_on_the_map_the_overview_is_empty() =>
        Assert.Empty(GameCatalog.ForOverview([]));

    [Fact]
    public void Every_image_in_the_catalog_exists()
    {
        var wwwroot = Path.Combine(FindRepoRoot(), "src", "Stjaerspil.Portal.Web", "wwwroot");
        foreach (var image in GameCatalog.All.SelectMany(g => g.Images))
            Assert.True(File.Exists(Path.Combine(wwwroot, image.TrimStart('/'))), $"Billedet mangler: {image}");
    }

    [Fact]
    public void Urls_are_unique_and_titles_short()
    {
        Assert.Equal(GameCatalog.All.Count, GameCatalog.All.Select(g => g.Url).Distinct().Count());
        Assert.All(GameCatalog.All, g => Assert.InRange(g.Title.Length, 1, FrontPageGames.MaxNameLength));
        Assert.All(GameCatalog.All, g => Assert.InRange(g.Description.Length, 1, 200));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Stjaerspil.Portal.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Fandt ikke repoets rod");
    }
}
