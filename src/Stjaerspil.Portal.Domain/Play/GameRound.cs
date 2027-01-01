using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Domain.Play;

/// <summary>
/// En spillet runde i et spil, til statistik over, hvor meget spillene bliver brugt, og hvor svære banerne er.
/// Sendes også uden login. Kun tal: spillet, banen, point, pokalen, et tilfældigt id for enheden (som spillet selv
/// laver) og profilen, når man er logget ind. Ingen IP-adresse, cookies eller headers. Slettes efter
/// <see cref="RetentionDays"/> dage og sammen med profilen.
/// </summary>
public sealed class GameRound
{
    public const int MaxLevel = 999;
    public const int MaxTrophyLength = 16;
    public const int RetentionDays = 365;

    private GameRound() { }

    public GameRound(string game, int level, long points, string? trophy, Guid? deviceId, Guid? profileId, DateTimeOffset now)
    {
        if (!ContentItem.IsValidKey(game, ContentItem.MaxGameLength)) throw new ArgumentException("Ugyldigt spil.", nameof(game));
        if (!IsValidLevel(level)) throw new ArgumentOutOfRangeException(nameof(level));
        if (!Score.IsValidPoints(points)) throw new ArgumentOutOfRangeException(nameof(points));
        if (!IsValidTrophy(trophy)) throw new ArgumentException("Ugyldig pokal.", nameof(trophy));
        Id = Guid.CreateVersion7(now);
        Game = game;
        Level = level;
        Points = points;
        Trophy = string.IsNullOrEmpty(trophy) ? null : trophy;
        DeviceId = deviceId;
        ProfileId = profileId;
        CreatedAt = now;
    }

    /// <summary>En runde i appen. Hverken enhed eller profil gemmes.</summary>
    /// <param name="id">Et tilfældigt nummer fra appen, så runden kun tæller én gang, selv om den sendes igen.</param>
    /// <param name="playedAt">Hvornår runden sluttede. Det kan være sendt længe efter.</param>
    public static GameRound FromApp(Guid id, string game, string platform, int level, long points, string? trophy, DateTimeOffset playedAt)
    {
        if (id == Guid.Empty) throw new ArgumentException("Ugyldigt id.", nameof(id));
        if (!Play.Platform.IsApp(platform)) throw new ArgumentException("Ugyldig platform.", nameof(platform));
        return new(game, level, points, trophy, null, null, playedAt) { Id = id, Platform = platform };
    }

    public Guid Id { get; private set; }
    public string Game { get; private set; } = "";

    /// <summary>Banen (0 = spillet har ingen baner).</summary>
    public int Level { get; private set; }

    public long Points { get; private set; }

    /// <summary>Pokalen eller medaljen, runden gav, som spillet kalder den (fx "bronze"). Null: ingen.</summary>
    public string? Trophy { get; private set; }

    /// <summary>Et tilfældigt id, spillet har lavet på enheden. Kan ikke føres tilbage til en person.</summary>
    public Guid? DeviceId { get; private set; }

    /// <summary>"ipad" eller "iphone". Null: hjemmesiden.</summary>
    public string? Platform { get; private set; }

    public Guid? ProfileId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static bool IsValidLevel(int level) => level is >= 0 and <= MaxLevel;

    /// <summary>Tom, eller små bogstaver, tal og bindestreg (som spillenes navne).</summary>
    public static bool IsValidTrophy(string? trophy) =>
        string.IsNullOrEmpty(trophy) || ContentItem.IsValidKey(trophy, MaxTrophyLength);
}
