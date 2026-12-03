using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application;

namespace Stjaerspil.Portal.Web.Auth;

/// <summary>
/// Hvilket spil kalder, og hvilke adresser stoler portalen på.
/// Spillene ligger på portalens eget domæne under /spil/&lt;navn&gt;/ og sender deres navn i headeren X-Stjaer-Spil.
/// De gamle subdomæner https://&lt;navn&gt;.stjaerspillet.dk (ét niveau, ikke www) virker stadig: de kendes på Origin
/// (CORS på spil-API'et) og må bruges som "tilbage"-adresse efter login.
/// </summary>
public sealed partial class GameOrigins(IOptions<PortalOptions> options)
{
    private PortalOptions Portal => options.Value;

    /// <summary>Er dette en Origin-header (scheme://host[:port]) fra et af vores spil?</summary>
    public bool IsAllowedOrigin(string? origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.AbsolutePath == "/" && string.IsNullOrEmpty(uri.Query)
        && IsGameUri(uri);

    /// <summary>Spillets navn (subdomænet, fx "bane") ud fra Origin-headeren, eller null hvis det ikke er et af vores spil.</summary>
    public string? GameName(string? origin) =>
        IsAllowedOrigin(origin) ? new Uri(origin!).IdnHost.ToLowerInvariant().Split('.')[0] : null;

    /// <summary>Headeren hvor et spil på portalens eget domæne (/spil/&lt;navn&gt;/) siger, hvem det er. Sættes af /sdk/stjaer.js.</summary>
    public const string GameHeader = "X-Stjaer-Spil";

    /// <summary>
    /// Spillets navn for et API-kald. Fra et gammelt subdomæne afgør Origin det (headeren kan ikke bruges til at
    /// udgive sig for et andet spil). Fra portalens eget domæne (ingen Origin, eller Origin = portalen selv) er det
    /// headeren <see cref="GameHeader"/>. Der er ingen isolation mellem spil på samme domæne; navnet adskiller kun indholdet.
    /// </summary>
    /// <param name="self">Portalens egen origin, fx "https://stjaerspillet.dk".</param>
    public string? GameName(string? origin, string? header, string self)
    {
        if (GameName(origin) is { } legacy) return legacy;
        var sameOrigin = string.IsNullOrEmpty(origin) || string.Equals(origin, self, StringComparison.OrdinalIgnoreCase);
        return sameOrigin && header is not null && Label().IsMatch(header) ? header : null;
    }

    /// <summary>
    /// Sikker "tilbage"-adresse: en lokal sti på portalen ("/profil/vaelg", "/spil/kirken/") eller en adresse på et gammelt spil-subdomæne.
    /// Alt andet (fremmede domæner, "//evil.dk", javascript:) giver null.
    /// </summary>
    public string? SafeReturnUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.Length > MaxReturnUrlLength || url.Any(char.IsControl)) return null;
        string result;
        if (url[0] == '/')
        {
            if (url.Length > 1 && (url[1] == '/' || url[1] == '\\')) return null;
            // Normaliser og %-kod (fx "/æ" -> "/%C3%A6"), så Location-headeren altid er ASCII.
            if (!Uri.TryCreate(LocalBase, url, out var local) || local.Host != LocalBase.Host) return null;
            result = local.PathAndQuery + local.Fragment;
        }
        else
        {
            // Unicode-værtsnavne (fx "tæst." eller fuldbredde-punktum) afvises: kun rene ASCII-spiladresser.
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !string.IsNullOrEmpty(uri.UserInfo)
                || uri.Host != uri.IdnHost || !IsGameUri(uri)) return null;
            result = uri.AbsoluteUri;
        }
        return result.Length <= MaxReturnUrlLength && result.All(c => c is > ' ' and <= '~') ? result : null;
    }

    /// <summary>Holder login-cookien (som gemmer adressen) et godt stykke under browserens 4 KB.</summary>
    public const int MaxReturnUrlLength = 1000;

    private static readonly Uri LocalBase = new("https://portal.invalid/");

    private bool IsGameUri(Uri uri)
    {
        if (string.IsNullOrWhiteSpace(Portal.GameDomain)) return false;
        var secure = uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort;
        var insecureOk = Portal.AllowInsecureGameOrigins && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        if (!secure && !insecureOk) return false;

        var suffix = "." + Portal.GameDomain.Trim('.').ToLowerInvariant();
        var host = uri.IdnHost.ToLowerInvariant();
        if (!host.EndsWith(suffix, StringComparison.Ordinal)) return false;
        var label = host[..^suffix.Length];
        return label != "www" && Label().IsMatch(label);
    }

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$")]
    private static partial Regex Label();

    /// <summary>Lægger ?tilbage=... på en portal-sti, hvis der er en tilbage-adresse.</summary>
    public static string WithReturn(string path, string? returnUrl) =>
        returnUrl is null ? path : $"{path}{(path.Contains('?') ? '&' : '?')}tilbage={Uri.EscapeDataString(returnUrl)}";
}
