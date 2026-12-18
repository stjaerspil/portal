namespace Stjaerspil.Portal.Domain.Accounts;

/// <summary>En spiller: den voksne selv eller et barn. Indhold, point mv. ejes af profilen.</summary>
public sealed class Profile
{
    public const int MaxNameLength = 30;

    private Profile() { }

    internal Profile(Guid accountId, string firstName, string avatar, int? birthYear, bool nameMayBeShown, bool isOwner, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        AccountId = accountId;
        IsOwner = isOwner;
        CreatedAt = now;
        Update(firstName, avatar, birthYear, nameMayBeShown, now);
    }

    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public string FirstName { get; private set; } = "";
    public string Avatar { get; private set; } = "";
    public int? BirthYear { get; private set; }
    public bool NameMayBeShown { get; private set; }

    /// <summary>
    /// Må det, profilen bygger i spillene (fx gården), ses af andre spillere? Styres af den voksne på Min side.
    /// Gælder vinduer (<see cref="Play.Showcase"/>), som vises uden godkendelse.
    /// </summary>
    public bool ShowcaseVisible { get; private set; } = true;

    /// <summary>Kontoens egen (den voksnes) profil.</summary>
    public bool IsOwner { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void Update(string firstName, string avatar, int? birthYear, bool nameMayBeShown, DateTimeOffset now)
    {
        var name = (firstName ?? "").Trim();
        if (name.Length is 0 or > MaxNameLength)
            throw new ArgumentException($"Navnet skal være 1-{MaxNameLength} tegn.", nameof(firstName));
        if (!Figur.TryParse(avatar, out var figur))
            throw new ArgumentException("Ukendt figur.", nameof(avatar));
        if (birthYear is { } y && (y < now.Year - 120 || y > now.Year))
            throw new ArgumentException("Ugyldigt fødselsår.", nameof(birthYear));

        FirstName = name;
        Avatar = figur.Noegle; // altid den fulde nøgle, også når en gammel (fx "fox") sendes
        BirthYear = birthYear;
        NameMayBeShown = nameMayBeShown;
    }

    public void SetShowcaseVisible(bool value) => ShowcaseVisible = value;
}
