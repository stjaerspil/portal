using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Domain.Play;

/// <summary>
/// Et besøg i et spil: fra siden åbnes, til den lukkes, til statistik over, hvilke spil der bliver spillet, også uden
/// login. Kun spillet, tidspunktet, sekunderne, et tilfældigt nummer for enheden, og om der var logget ind. Aldrig
/// hvilken konto eller profil, og ingen IP-adresse, cookies eller headers. Slettes efter <see cref="RetentionDays"/> dage.
/// </summary>
public sealed class GameVisit
{
    public const int MaxSeconds = 12 * 60 * 60;
    public const int RetentionDays = 365;

    private GameVisit() { }

    /// <param name="id">Et tilfældigt id for besøget, lavet af SDK'et, så samme besøg kan melde sin tid flere gange.</param>
    public GameVisit(Guid id, string game, Guid? deviceId, bool loggedIn, int seconds, DateTimeOffset now)
    {
        if (id == Guid.Empty) throw new ArgumentException("Ugyldigt id.", nameof(id));
        if (!ContentItem.IsValidKey(game, ContentItem.MaxGameLength)) throw new ArgumentException("Ugyldigt spil.", nameof(game));
        if (!IsValidSeconds(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        Id = id;
        Game = game;
        DeviceId = deviceId;
        LoggedIn = loggedIn;
        Seconds = seconds;
        // Kom den første melding ikke frem, begyndte besøget mindst så længe siden.
        StartedAt = now.AddSeconds(-seconds);
    }

    /// <summary>Et besøg i appen. Hverken enhed eller login gemmes: nummeret er nyt hver gang, så besøg kan ikke bindes sammen.</summary>
    /// <param name="startedAt">Hvornår besøget begyndte. Det kan være sendt længe efter.</param>
    public static GameVisit FromApp(Guid id, string game, string platform, int seconds, DateTimeOffset startedAt)
    {
        if (!Play.Platform.IsApp(platform)) throw new ArgumentException("Ugyldig platform.", nameof(platform));
        return new(id, game, null, false, seconds, startedAt) { Platform = platform, StartedAt = startedAt };
    }

    public Guid Id { get; private set; }
    public string Game { get; private set; } = "";

    /// <summary>Enhedens tilfældige nummer (samme som ved spillede runder). Null, hvis browseren ikke kan gemme det.</summary>
    public Guid? DeviceId { get; private set; }

    /// <summary>"ipad" eller "iphone". Null: hjemmesiden.</summary>
    public string? Platform { get; private set; }

    /// <summary>Var der logget ind, da besøget begyndte? Kun hjemmesiden siger det; fra appen er det altid falsk.</summary>
    public bool LoggedIn { get; private set; }

    /// <summary>Hvor længe spillet har været fremme på skærmen.</summary>
    public int Seconds { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public static bool IsValidSeconds(int seconds) => seconds is >= 0 and <= MaxSeconds;
}
