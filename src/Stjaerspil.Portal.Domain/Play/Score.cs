using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Domain.Play;

/// <summary>
/// En profils bedste point i et spil, til spillets rangliste (fx top 100 i Hullet). Kun et tal: ingen fri tekst.
/// Portalen gemmer kun den bedste, så en dårlig runde aldrig tager pladsen fra en god. Slettes sammen med profilen.
/// </summary>
public sealed class Score
{
    /// <summary>Et loft, så et tal fra et fejlramt eller snydt spil ikke kan fylde hele listen med vrøvl.</summary>
    public const long MaxPoints = 100_000_000;

    private Score() { }

    public Score(string game, Guid profileId, long points, DateTimeOffset now)
    {
        if (!ContentItem.IsValidKey(game, ContentItem.MaxGameLength)) throw new ArgumentException("Ugyldigt spil.", nameof(game));
        if (!IsValidPoints(points)) throw new ArgumentOutOfRangeException(nameof(points));
        Id = Guid.CreateVersion7(now);
        Game = game;
        ProfileId = profileId;
        Points = points;
        CreatedAt = now;
        AchievedAt = now;
        Rounds = 1;
    }

    public Guid Id { get; private set; }
    public string Game { get; private set; } = "";
    public Guid ProfileId { get; private set; }

    /// <summary>Den bedste runde.</summary>
    public long Points { get; private set; }

    /// <summary>Hvornår den bedste runde blev spillet. Ved lige mange point står den, der kom først, øverst.</summary>
    public DateTimeOffset AchievedAt { get; private set; }

    /// <summary>Hvor mange runder profilen har sendt.</summary>
    public int Rounds { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static bool IsValidPoints(long points) => points is >= 0 and <= MaxPoints;

    /// <summary>En ny runde. Giver true, hvis den slog den bedste.</summary>
    public bool Submit(long points, DateTimeOffset now)
    {
        if (!IsValidPoints(points)) throw new ArgumentOutOfRangeException(nameof(points));
        Rounds++;
        if (points <= Points) return false;
        Points = points;
        AchievedAt = now;
        return true;
    }
}
