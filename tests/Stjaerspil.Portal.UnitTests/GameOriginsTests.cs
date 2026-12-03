using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.UnitTests;

public class GameOriginsTests
{
    private static readonly GameOrigins Games = new(Options.Create(new PortalOptions { GameDomain = "stjaerspillet.dk" }));

    [Theory]
    [InlineData("https://test.stjaerspillet.dk", true)]
    [InlineData("https://bane-bygger.stjaerspillet.dk", true)]
    [InlineData("https://TEST.stjaerspillet.dk", true)]
    [InlineData("https://stjaerspillet.dk", false)]
    [InlineData("https://www.stjaerspillet.dk", false)]
    [InlineData("http://test.stjaerspillet.dk", false)]
    [InlineData("https://test.stjaerspillet.dk:8443", false)]
    [InlineData("https://a.b.stjaerspillet.dk", false)]
    [InlineData("https://teststjaerspillet.dk", false)]
    [InlineData("https://test.stjaerspillet.dk.evil.dk", false)]
    [InlineData("https://evil.dk", false)]
    [InlineData("null", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_game_subdomains_over_https_are_allowed_origins(string? origin, bool allowed) =>
        Assert.Equal(allowed, Games.IsAllowedOrigin(origin));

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
    // Gamle subdomæner: Origin afgør det, og headeren kan ikke bruges til at udgive sig for et andet spil.
    [InlineData("https://borg.stjaerspillet.dk", null, "borg")]
    [InlineData("https://borg.stjaerspillet.dk", "aos", "borg")]
    // Fremmede sider får aldrig et spilnavn.
    [InlineData("https://evil.dk", "kirken", null)]
    [InlineData("null", "kirken", null)]
    public void Game_name_comes_from_the_header_on_our_own_domain_and_from_origin_on_old_subdomains(string? origin, string? header, string? expected) =>
        Assert.Equal(expected, Games.GameName(origin, header, "https://stjaerspillet.dk"));

    [Theory]
    [InlineData("/profil/vaelg", "/profil/vaelg")]
    [InlineData("/", "/")]
    [InlineData("/spil/kirken/", "/spil/kirken/")]
    [InlineData("/spil/aos/?bane=3#start", "/spil/aos/?bane=3#start")]
    [InlineData("https://test.stjaerspillet.dk/bane?id=3", "https://test.stjaerspillet.dk/bane?id=3")]
    [InlineData("https://test.stjaerspillet.dk", "https://test.stjaerspillet.dk/")]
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
    [InlineData("https://test.stjaerspillet.dk/æ", "https://test.stjaerspillet.dk/%C3%A6")]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Return_url_is_local_path_or_game(string? url, string? expected) =>
        Assert.Equal(expected, Games.SafeReturnUrl(url));

    [Fact]
    public void Long_return_urls_are_rejected() =>
        Assert.Null(Games.SafeReturnUrl("/" + new string('a', GameOrigins.MaxReturnUrlLength)));

    [Fact]
    public void Nothing_is_allowed_without_a_game_domain()
    {
        var none = new GameOrigins(Options.Create(new PortalOptions()));
        Assert.False(none.IsAllowedOrigin("https://test.stjaerspillet.dk"));
        Assert.Null(none.SafeReturnUrl("https://test.stjaerspillet.dk/"));
        Assert.Equal("/x", none.SafeReturnUrl("/x"));
    }

    [Fact]
    public void Insecure_origins_only_when_enabled()
    {
        var dev = new GameOrigins(Options.Create(new PortalOptions { GameDomain = "stjaerspil.test", AllowInsecureGameOrigins = true }));
        Assert.True(dev.IsAllowedOrigin("http://spil.stjaerspil.test:5123"));
        Assert.False(dev.IsAllowedOrigin("http://evil.test:5123"));
    }

    [Fact]
    public void With_return_appends_encoded_parameter()
    {
        Assert.Equal("/profil/ny", GameOrigins.WithReturn("/profil/ny", null));
        Assert.Equal("/profil/ny?tilbage=https%3A%2F%2Ftest.stjaerspillet.dk%2F", GameOrigins.WithReturn("/profil/ny", "https://test.stjaerspillet.dk/"));
        Assert.Equal("/profil/barn?foerste=1&tilbage=%2Fx", GameOrigins.WithReturn("/profil/barn?foerste=1", "/x"));
    }
}
