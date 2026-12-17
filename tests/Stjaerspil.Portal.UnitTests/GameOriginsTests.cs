using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.UnitTests;

public class GameOriginsTests
{
    private static readonly GameOrigins Games = new();

    [Theory]
    // Spil på portalens eget domæne: navnet kommer fra headeren (GET har ingen Origin, POST har portalens).
    [InlineData(null, "kirken", "kirken")]
    [InlineData("", "aos", "aos")]
    [InlineData("https://stjaerspillet.dk", "bane-bygger", "bane-bygger")]
    [InlineData("https://STJAERSPILLET.dk", "borg", "borg")]
    [InlineData(null, null, null)]
    [InlineData(null, "", null)]
    [InlineData(null, "Kirken", null)]
    [InlineData(null, "../admin", null)]
    [InlineData(null, "a b", null)]
    [InlineData(null, "-x", null)]
    // De gamle subdomæner er væk (17/12-2026) og får heller ikke et spilnavn.
    [InlineData("https://borg.stjaerspillet.dk", null, null)]
    [InlineData("https://borg.stjaerspillet.dk", "aos", null)]
    // Fremmede sider får aldrig et spilnavn.
    [InlineData("https://evil.dk", "kirken", null)]
    [InlineData("null", "kirken", null)]
    public void Game_name_comes_from_the_header_and_only_on_our_own_domain(string? origin, string? header, string? expected) =>
        Assert.Equal(expected, Games.GameName(origin, header, "https://stjaerspillet.dk"));

    [Theory]
    [InlineData("/profil/vaelg", "/profil/vaelg")]
    [InlineData("/", "/")]
    [InlineData("/spil/kirken/", "/spil/kirken/")]
    [InlineData("/spil/aos/?bane=3#start", "/spil/aos/?bane=3#start")]
    [InlineData("https://test.stjaerspillet.dk/bane?id=3", null)]
    [InlineData("https://stjaerspillet.dk/spil/aos/", null)]
    [InlineData("//evil.dk", null)]
    [InlineData("/\\evil.dk", null)]
    [InlineData("https://evil.dk/", null)]
    [InlineData("https://user@test.stjaerspillet.dk/", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("http://test.stjaerspillet.dk/", null)]
    [InlineData("/a\nb", null)]
    [InlineData("/æ?x=ø", "/%C3%A6?x=%C3%B8")]
    [InlineData("https://tæst.stjaerspillet.dk/x", null)]
    [InlineData("https://test\u3002stjaerspillet\u3002dk/", null)]
    [InlineData("https://\uFF54est.stjaerspillet.dk/", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Return_url_is_only_a_local_path(string? url, string? expected) =>
        Assert.Equal(expected, Games.SafeReturnUrl(url));

    [Fact]
    public void Long_return_urls_are_rejected() =>
        Assert.Null(Games.SafeReturnUrl("/" + new string('a', GameOrigins.MaxReturnUrlLength)));

    [Fact]
    public void With_return_appends_encoded_parameter()
    {
        Assert.Equal("/profil/ny", GameOrigins.WithReturn("/profil/ny", null));
        Assert.Equal("/profil/ny?tilbage=https%3A%2F%2Ftest.stjaerspillet.dk%2F", GameOrigins.WithReturn("/profil/ny", "https://test.stjaerspillet.dk/"));
        Assert.Equal("/profil/barn?foerste=1&tilbage=%2Fx", GameOrigins.WithReturn("/profil/barn?foerste=1", "/x"));
    }
}
