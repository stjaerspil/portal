using Stjaerspil.Portal.Application;
using Stjaerspil.Portal.Web.Hosting;

namespace Stjaerspil.Portal.UnitTests;

public class CanonicalHostTests
{
    private static readonly PortalOptions Options = new()
    {
        CanonicalHost = "stjaerspillet.dk",
        RedirectHosts = ["www.stjaerspillet.dk", "stjaerspil.dk", "www.stjaerspil.dk"],
    };

    [Theory]
    [InlineData("www.stjaerspillet.dk", "/", "https://stjaerspillet.dk/")]
    [InlineData("WWW.Stjaerspillet.dk", "/privatliv?a=1", "https://stjaerspillet.dk/privatliv?a=1")]
    [InlineData("www.stjaerspillet.dk:443", "/x", "https://stjaerspillet.dk/x")]
    [InlineData("www.stjaerspillet.dk.", "/", "https://stjaerspillet.dk/")]
    [InlineData("stjaerspil.dk", "/a?b=c", "https://stjaerspillet.dk/a?b=c")]
    [InlineData("www.stjaerspil.dk", "/", "https://stjaerspillet.dk/")]
    public void Listed_hosts_are_redirected_to_canonical_host(string host, string path, string expected) =>
        Assert.Equal(expected, CanonicalHost.GetRedirectUrl(Options, host, path));

    [Theory]
    [InlineData("stjaerspillet.dk")]
    [InlineData("borg.stjaerspillet.dk")]
    [InlineData("localhost:5274")]
    [InlineData("")]
    public void Other_hosts_are_left_alone(string host) =>
        Assert.Null(CanonicalHost.GetRedirectUrl(Options, host, "/"));

    [Fact]
    public void Empty_canonical_host_disables_redirect() =>
        Assert.Null(CanonicalHost.GetRedirectUrl(new PortalOptions { RedirectHosts = ["www.stjaerspillet.dk"] }, "www.stjaerspillet.dk", "/"));

    [Fact]
    public void Canonical_host_in_redirect_list_does_not_loop() =>
        Assert.Null(CanonicalHost.GetRedirectUrl(new PortalOptions { CanonicalHost = "stjaerspillet.dk", RedirectHosts = ["stjaerspillet.dk"] }, "stjaerspillet.dk", "/"));
}
