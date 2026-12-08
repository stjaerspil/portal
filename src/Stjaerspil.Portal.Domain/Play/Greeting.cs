using System.Text.RegularExpressions;
using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Domain.Play;

/// <summary>
/// En hilsen fra én profil til en andens vindue: kun en fast kode fra spillet, aldrig fri tekst.
/// Koden kan have en art og et mål adskilt af kolon, fx "hjerte", "vand:mark-3" eller senere "bod:plads-2".
/// Arten (før første kolon) gemmes for sig, så regler pr. art (fx en vejbod) kan komme til uden ny tabel.
/// Slettes efter <see cref="RetentionDays"/> dage, og sammen med vinduet eller afsenderen.
/// </summary>
public sealed partial class Greeting
{
    public const int MaxCodeLength = 32;
    public const int RetentionDays = 14;

    private Greeting() { }

    public Greeting(string game, Guid showcaseId, Guid senderProfileId, string code, DateTimeOffset now)
    {
        if (!ContentItem.IsValidKey(game, ContentItem.MaxGameLength)) throw new ArgumentException("Ugyldigt spil.", nameof(game));
        if (!IsValidCode(code)) throw new ArgumentException("Ugyldig kode.", nameof(code));
        Id = Guid.CreateVersion7(now);
        Game = game;
        ShowcaseId = showcaseId;
        SenderProfileId = senderProfileId;
        Code = code;
        Kind = KindOf(code);
        Day = DanishDay.Of(now);
        CreatedAt = now;
    }

    public Guid Id { get; private set; }
    public string Game { get; private set; } = "";
    public Guid ShowcaseId { get; private set; }
    public Guid SenderProfileId { get; private set; }
    public string Code { get; private set; } = "";

    /// <summary>Kodens art: delen før første kolon ("vand" for "vand:mark-3").</summary>
    public string Kind { get; private set; } = "";

    /// <summary>Den danske dato hilsenen blev sendt (til "højst én om dagen").</summary>
    public DateOnly Day { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static string KindOf(string code)
    {
        var colon = code.IndexOf(':');
        return colon < 0 ? code : code[..colon];
    }

    /// <summary>Små bogstaver, tal, bindestreg og kolon. Højst 32 tegn.</summary>
    public static bool IsValidCode(string? value) =>
        value is not null && value.Length <= MaxCodeLength && Code_().IsMatch(value);

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?(?::[a-z0-9](?:[a-z0-9-]*[a-z0-9])?)*$")]
    private static partial Regex Code_();
}
