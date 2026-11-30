using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.UnitTests;

public class FrontPageGamesTests
{
    // Står i stedet for GameOrigins.SafeReturnUrl: lokale stier og spil-subdomæner er sikre.
    private static string? Safe(string? url) =>
        url is not null && (url.StartsWith('/') || url.StartsWith("https://test.stjaerspillet.dk", StringComparison.Ordinal)) ? url : null;

    private static GameLink Game(string place, string name = "Testspil", string url = "https://test.stjaerspillet.dk/") =>
        new() { Place = place, Name = name, Url = url };

    [Fact]
    public void Valid_games_are_kept_in_order_and_normalised()
    {
        var games = FrontPageGames.Select([Game(" Kirken ", " Kirkespil "), Game("tavernaen", url: "/spil/x")], Safe, out var skipped);

        Assert.Empty(skipped);
        Assert.Collection(games,
            g => { Assert.Equal("kirken", g.Place); Assert.Equal("Kirkespil", g.Name); Assert.Equal("https://test.stjaerspillet.dk/", g.Url); },
            g => { Assert.Equal("tavernaen", g.Place); Assert.Equal("/spil/x", g.Url); });
    }

    [Theory]
    [InlineData("raadhuset", "Spil", "https://test.stjaerspillet.dk/")]   // ukendt sted
    [InlineData("kirken", "", "https://test.stjaerspillet.dk/")]          // intet navn
    [InlineData("kirken", "Spil", "https://evil.example/")]               // fremmed adresse
    [InlineData("kirken", "Spil", "javascript:alert(1)")]
    [InlineData("kirken", "Spil", "")]
    public void Invalid_games_are_skipped(string place, string name, string url)
    {
        var games = FrontPageGames.Select([Game(place, name, url)], Safe, out var skipped);

        Assert.Empty(games);
        Assert.Single(skipped);
    }

    [Fact]
    public void Too_long_name_is_skipped() =>
        Assert.Empty(FrontPageGames.Select([Game("kirken", new string('a', FrontPageGames.MaxNameLength + 1))], Safe, out _));

    [Fact]
    public void Only_first_game_per_place_is_used()
    {
        var games = FrontPageGames.Select([Game("kirken", "Første"), Game("kirken", "Anden")], Safe, out var skipped);

        Assert.Equal("Første", Assert.Single(games).Name);
        Assert.Equal("Anden", Assert.Single(skipped).Name);
    }

    [Fact]
    public void No_configuration_gives_no_games() =>
        Assert.Empty(FrontPageGames.Select(null, Safe, out _));

    [Fact]
    public void Places_match_the_map_script()
    {
        var script = File.ReadAllText(Path.Combine(FindRepoRoot(), "src", "Stjaerspil.Portal.Web", "wwwroot", "js", "kort.js"));
        foreach (var place in FrontPageGames.Places)
            Assert.Contains($"{{id:'{place}',", script);
        Assert.Equal(FrontPageGames.Places.Count, System.Text.RegularExpressions.Regex.Matches(script, @"\{id:'[a-z]+',\s+name:").Count);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Stjaerspil.Portal.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Fandt ikke repoets rod.");
    }
}
