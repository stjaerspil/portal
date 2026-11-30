using System.Net;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.UnitTests;

public class IpKeyTests
{
    [Fact]
    public void Ipv4_is_kept() => Assert.Equal("203.0.113.7", IpKey.For(IPAddress.Parse("203.0.113.7")));

    [Fact]
    public void Ipv4_mapped_ipv6_is_ipv4() => Assert.Equal("203.0.113.7", IpKey.For(IPAddress.Parse("::ffff:203.0.113.7")));

    [Fact]
    public void Ipv6_is_grouped_per_64() =>
        Assert.Equal(
            IpKey.For(IPAddress.Parse("2001:db8:1:2:aaaa::1")),
            IpKey.For(IPAddress.Parse("2001:db8:1:2:bbbb::9")));

    [Fact]
    public void Different_ipv6_64s_differ() =>
        Assert.NotEqual(
            IpKey.For(IPAddress.Parse("2001:db8:1:2::1")),
            IpKey.For(IPAddress.Parse("2001:db8:1:3::1")));

    [Fact]
    public void Null_is_null() => Assert.Null(IpKey.For(null));
}
