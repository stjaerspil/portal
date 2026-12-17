using System.Text.RegularExpressions;

namespace Stjaerspil.Portal.Web.Auth;

/// <summary>
/// Hvilket spil kalder, og hvilke "tilbage"-adresser portalen stoler på.
/// Alle spil ligger på portalens eget domæne under /spil/&lt;navn&gt;/ og sender deres navn i headeren X-Stjaer-Spil.
/// De gamle subdomæner (https://&lt;navn&gt;.stjaerspillet.dk) er ikke længere med (Martin 17/12-2026).
/// </summary>
public sealed partial class GameOrigins
{
    /// <summary>Headeren hvor et spil på portalens eget domæne (/spil/&lt;navn&gt;/) siger, hvem det er. Sættes af /sdk/stjaer.js.</summary>
    public const string GameHeader = "X-Stjaer-Spil";

    /// <summary>
    /// Spillets navn for et API-kald: headeren <see cref="GameHeader"/>, når kaldet kommer fra portalens eget domæne
    /// (ingen Origin, eller Origin = portalen selv). Der er ingen isolation mellem spil på samme domæne; navnet adskiller kun indholdet.
    /// </summary>
    /// <param name="self">Portalens egen origin, fx "https://stjaerspillet.dk".</param>
    public string? GameName(string? origin, string? header, string self)
    {
        var sameOrigin = string.IsNullOrEmpty(origin) || string.Equals(origin, self, StringComparison.OrdinalIgnoreCase);
        return sameOrigin && header is not null && Label().IsMatch(header) ? header : null;
    }

    /// <summary>
    /// Sikker "tilbage"-adresse: kun en lokal sti på portalen ("/profil/vaelg", "/spil/kirken/").
    /// Alt andet (fulde adresser, "//evil.dk", javascript:) giver null.
    /// </summary>
    public string? SafeReturnUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.Length > MaxReturnUrlLength || url.Any(char.IsControl)) return null;
        if (url[0] != '/' || (url.Length > 1 && (url[1] == '/' || url[1] == '\\'))) return null;
        // Normaliser og %-kod (fx "/æ" -> "/%C3%A6"), så Location-headeren altid er ASCII.
        if (!Uri.TryCreate(LocalBase, url, out var local) || local.Host != LocalBase.Host) return null;
        var result = local.PathAndQuery + local.Fragment;
        return result.Length <= MaxReturnUrlLength && result.All(c => c is > ' ' and <= '~') ? result : null;
    }

    /// <summary>Holder login-cookien (som gemmer adressen) et godt stykke under browserens 4 KB.</summary>
    public const int MaxReturnUrlLength = 1000;

    private static readonly Uri LocalBase = new("https://portal.invalid/");

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$")]
    private static partial Regex Label();

    /// <summary>Lægger ?tilbage=... på en portal-sti, hvis der er en tilbage-adresse.</summary>
    public static string WithReturn(string path, string? returnUrl) =>
        returnUrl is null ? path : $"{path}{(path.Contains('?') ? '&' : '?')}tilbage={Uri.EscapeDataString(returnUrl)}";
}
