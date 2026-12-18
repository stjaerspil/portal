using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Web.Figurer;

/// <summary>
/// Sætter barnets figur sammen til én SVG ud fra delene i figur-dele.json, som tegnekoden (tools/figur/) skriver.
/// Rækkefølgen er den samme som `saetSammen` i tools/figur/figur.mjs. Ret tegningerne dér, ikke i JSON-filen.
/// </summary>
public sealed class FigurTegner
{
    private readonly Dele _dele;
    private readonly ConcurrentDictionary<Figur, byte[]> _cache = new();

    public FigurTegner()
    {
        using var s = typeof(FigurTegner).Assembly.GetManifestResourceStream("Stjaerspil.Portal.Web.Figurer.figur-dele.json")
                      ?? throw new InvalidOperationException("figur-dele.json mangler.");
        _dele = JsonSerializer.Deserialize<Dele>(s, new JsonSerializerOptions(JsonSerializerDefaults.Web))
                ?? throw new InvalidOperationException("figur-dele.json kunne ikke læses.");
        if (_dele.Dyr.Length != Figur.AntalDyr || _dele.Farver.Length != Figur.AntalFarver
            || _dele.Hovedpynt.Length != Figur.AntalHovedpynt || _dele.Ting.Length != Figur.AntalTing
            || _dele.Baggrunde.Length != Figur.AntalBaggrunde)
            throw new InvalidOperationException("figur-dele.json passer ikke til Figur.cs. Kør node tools/figur/skriv.mjs.");
        for (var i = 0; i < _dele.Dyr.Length; i++)
            if (_dele.Dyr[i].Id != Avatars.All[i].Key)
                throw new InvalidOperationException($"Dyr nr. {i} hedder {_dele.Dyr[i].Id} i tegnekoden, men {Avatars.All[i].Key} i Avatars.cs.");
    }

    /// <summary>Figuren som SVG-tekst. <paramref name="id"/> gør klip og farveforløb unikke på en side med flere figurer.</summary>
    public string Tegn(Figur f, string id = "f")
    {
        var dyr = _dele.Dyr[f.Dyr];
        var farve = _dele.Farver[f.Farve].Farve;
        var ting = _dele.Ting[f.Ting];
        var regnbue = farve == "regnbue";
        var sb = new StringBuilder(8192)
            .Append(_dele.Start).Append(regnbue ? _dele.Regnbue : "").Append(_dele.Midt)
            .Append(_dele.Baggrunde[f.Baggrund].Svg).Append(ting.Bag).Append(farve is null ? dyr.Krop : dyr.KropFarvet).Append(ting.Hals)
            .Append(_dele.HovedStart).Append(farve is null ? dyr.Hoved : dyr.HovedFarvet).Append(dyr.Ansigt[f.Ting])
            .Append(_dele.Hovedpynt[f.Hovedpynt].Svg).Append(_dele.Slut);
        if (farve is not null) sb.Replace("{FARVE}", regnbue ? "url(#{ID}-r)" : farve);
        return sb.Replace("{ID}", id).ToString();
    }

    /// <summary>Figuren som UTF-8, gemt efter første gang (højst 122.880 forskellige, typisk få).</summary>
    public byte[] TegnBytes(Figur f) => _cache.GetOrAdd(f, x => Encoding.UTF8.GetBytes(Tegn(x)));

    private sealed record Dele(string Start, string Regnbue, string Midt, string HovedStart, string Slut,
        DyrDele[] Dyr, FarveDel[] Farver, SvgDel[] Hovedpynt, TingDel[] Ting, SvgDel[] Baggrunde);
    private sealed record DyrDele(string Id, string Navn, string Krop, string KropFarvet, string Hoved, string HovedFarvet, string[] Ansigt);
    private sealed record FarveDel(string Id, string? Farve);
    private sealed record SvgDel(string Id, string Svg);
    private sealed record TingDel(string Id, string Bag, string Hals);
}

public static class FigurEndpoints
{
    /// <summary>GET /figur/{nøgle}.svg: figurens billede. Nøglen beskriver billedet, så det må gemmes i et år.</summary>
    public static IEndpointRouteBuilder MapFigur(this IEndpointRouteBuilder app)
    {
        app.MapGet("/figur/{noegle}.svg", (string noegle, FigurTegner tegner, HttpContext http) =>
        {
            if (!Figur.TryParse(noegle, out var f)) return Results.NotFound();
            // Gamle og ikke-kanoniske nøgler sendes videre til den ene adresse, så de caches ét sted.
            if (f.Noegle != noegle) return Results.Redirect($"/figur/{f.Noegle}.svg", permanent: true);
            http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            // Billedet vises også i spillene på /spil/..., som har samme oprindelse.
            http.Response.Headers.ContentSecurityPolicy = "default-src 'none'";
            return Results.Bytes(tegner.TegnBytes(f), "image/svg+xml; charset=utf-8");
        }).ExcludeFromDescription();
        return app;
    }
}
