using System.Net;
using System.Net.Sockets;

namespace Stjaerspil.Portal.Web.Auth;

/// <summary>Nøgle til lofter pr. IP. IPv6 samles pr. /64, da én bruger typisk råder over et helt /64.</summary>
public static class IpKey
{
    public static string? For(IPAddress? address)
    {
        if (address is null) return null;
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (address.AddressFamily != AddressFamily.InterNetworkV6) return address.ToString();

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes) + "/64";
    }
}
