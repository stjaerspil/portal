using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Domain.Play;

/// <summary>
/// Privat gemt spiltilstand: én profils egne data i ét spil under et navn (fx "gaard"). Ingen andre kan se den,
/// og den skal ikke godkendes. Portalen ser data som uigennemsigtig JSON. Slettes sammen med profilen.
/// </summary>
public sealed class SavedState
{
    public const int MaxNameLength = 32;
    public const int MaxDataBytes = 1024 * 1024;

    /// <summary>Højst så mange navne pr. profil pr. spil.</summary>
    public const int MaxPerProfilePerGame = 20;

    private SavedState() { }

    public SavedState(string game, Guid profileId, string name, string data, DateTimeOffset now)
    {
        if (!ContentItem.IsValidKey(game, ContentItem.MaxGameLength)) throw new ArgumentException("Ugyldigt spil.", nameof(game));
        if (!ContentItem.IsValidKey(name, MaxNameLength)) throw new ArgumentException("Ugyldigt navn.", nameof(name));
        Id = Guid.CreateVersion7(now);
        Game = game;
        ProfileId = profileId;
        Name = name;
        CreatedAt = now;
        Change(data, now);
    }

    public Guid Id { get; private set; }
    public string Game { get; private set; } = "";
    public Guid ProfileId { get; private set; }

    /// <summary>Spillets eget navn på gemningen: små bogstaver, tal og bindestreg.</summary>
    public string Name { get; private set; } = "";

    public string Data { get; private set; } = "";

    /// <summary>Tæller op ved hver gemning. Spillet kan sende den med, så to enheder ikke overskriver hinanden uset.</summary>
    public long Version { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void Change(string data, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(data) || System.Text.Encoding.UTF8.GetByteCount(data) > MaxDataBytes)
            throw new ArgumentException("Data er for store.", nameof(data));
        Data = data;
        Version++;
        UpdatedAt = now;
    }
}
