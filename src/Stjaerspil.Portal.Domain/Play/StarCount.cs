using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Domain.Play;

/// <summary>
/// En profils stjerner i ét spil, som spillet selv har talt sammen. Vises på "Mine stjerner". Tallet kan kun vokse, så barnet aldrig mister
/// stjerner, heller ikke når en anden enhed ikke har det hele med. Slettes sammen med profilen.
/// </summary>
public sealed class StarCount
{
    /// <summary>Et loft, så et fejlramt spil ikke kan fylde summen med vrøvl.</summary>
    public const int MaxStars = 10_000;

    private StarCount() { }

    public StarCount(string game, Guid profileId, int stars, DateTimeOffset now)
    {
        if (!ContentItem.IsValidKey(game, ContentItem.MaxGameLength)) throw new ArgumentException("Ugyldigt spil.", nameof(game));
        if (!IsValid(stars)) throw new ArgumentOutOfRangeException(nameof(stars));
        Id = Guid.CreateVersion7(now);
        Game = game;
        ProfileId = profileId;
        Stars = stars;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }
    public string Game { get; private set; } = "";
    public Guid ProfileId { get; private set; }
    public int Stars { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static bool IsValid(int stars) => stars is >= 0 and <= MaxStars;

    /// <summary>Et nyt tal fra spillet. Et lavere tal ændrer ikke noget.</summary>
    public void Raise(int stars, DateTimeOffset now)
    {
        if (!IsValid(stars)) throw new ArgumentOutOfRangeException(nameof(stars));
        if (stars <= Stars) return;
        Stars = stars;
        UpdatedAt = now;
    }
}
