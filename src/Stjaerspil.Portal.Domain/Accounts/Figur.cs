using System.Globalization;

namespace Stjaerspil.Portal.Domain.Accounts;

/// <summary>
/// Barnets figur, bygget af fem lag: dyr, farve, hovedpynt, ting og baggrund.
/// Nøglen er "&lt;dyr&gt;-&lt;farve&gt;-&lt;hovedpynt&gt;-&lt;ting&gt;-&lt;baggrund&gt;", fx "fox-2-1-0-5". Tallene er pladser i tegnekoden
/// (tools/figur/figur.mjs). En gammel nøgle med kun dyret (fx "fox") er dyret i egen farve uden pynt.
/// </summary>
public readonly record struct Figur(int Dyr, int Farve, int Hovedpynt, int Ting, int Baggrund)
{
    public const int AntalFarver = 8;
    public const int AntalHovedpynt = 12;
    public const int AntalTing = 8;
    public const int AntalBaggrunde = 8;

    public static int AntalDyr => Avatars.All.Count;

    /// <summary>Navnene på lagenes valg (til skærmlæsere), i tegnekodens rækkefølge.</summary>
    public static readonly string[] FarveNavne = ["Egen farve", "Rød", "Blå", "Grøn", "Lilla", "Guld", "Sort", "Regnbue"];
    public static readonly string[] HovedpyntNavne =
        ["Ingen hovedpynt", "Krone", "Cowboyhat", "Hue", "Sløjfe", "Pirathat", "Byggehjelm", "Blomsterkrans", "Troldmandshat", "Vikinghjelm", "Kasket", "Høretelefoner"];
    public static readonly string[] TingNavne = ["Ingen ting", "Briller", "Solbriller", "Tørklæde", "Butterfly", "Medalje", "Perlekæde", "Kappe"];
    public static readonly string[] BaggrundNavne = ["Himmelblå", "Rosa", "Myntegrøn", "Solgul", "Lavendel", "Abrikos", "Stjernenat", "Prikker"];

    public string DyrNoegle => Avatars.All[Dyr].Key;

    public string Noegle => string.Create(CultureInfo.InvariantCulture, $"{DyrNoegle}-{Farve}-{Hovedpynt}-{Ting}-{Baggrund}");

    public static bool TryParse(string? noegle, out Figur figur)
    {
        figur = default;
        if (string.IsNullOrEmpty(noegle) || noegle.Length > 32) return false;
        var dele = noegle.Split('-');
        var dyr = -1;
        for (var i = 0; i < Avatars.All.Count; i++)
            if (Avatars.All[i].Key == dele[0]) dyr = i;
        if (dyr < 0) return false;
        if (dele.Length == 1)
        {
            figur = new Figur(dyr, 0, 0, 0, 0);
            return true;
        }
        if (dele.Length != 5) return false;
        if (!Tal(dele[1], AntalFarver, out var farve) || !Tal(dele[2], AntalHovedpynt, out var pynt)
            || !Tal(dele[3], AntalTing, out var ting) || !Tal(dele[4], AntalBaggrunde, out var bund)) return false;
        figur = new Figur(dyr, farve, pynt, ting, bund);
        return true;
    }

    /// <summary>Tilfældig figur i dyrets egen farve, så børn, der ikke vælger selv, får noget pænt.</summary>
    public static Figur Tilfaeldig(Random random) =>
        new(random.Next(AntalDyr), 0, random.Next(AntalHovedpynt), random.Next(AntalTing), random.Next(AntalBaggrunde));

    // Kun "0" eller tal uden foranstillet nul, så hver figur har netop én nøgle.
    private static bool Tal(string s, int antal, out int tal)
    {
        tal = -1;
        if (s.Length is 0 or > 2 || (s.Length == 2 && s[0] == '0')) return false;
        foreach (var c in s)
            if (c is < '0' or > '9') return false;
        tal = int.Parse(s, CultureInfo.InvariantCulture);
        return tal < antal;
    }
}
