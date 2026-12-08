namespace Stjaerspil.Portal.Domain.Accounts;

/// <summary>Én konto = ét mobilnummer = én voksen. Har sin egen profil og 0..n børneprofiler.</summary>
public sealed class Account
{
    private Account() { }

    public Account(PhoneNumber phone, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        Phone = phone.Value;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }

    /// <summary>+45XXXXXXXX. Unikt.</summary>
    public string Phone { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }

    /// <summary>Må vi sende en sjælden besked om nyt? Separat fra login (særskilt flueben).</summary>
    public bool WantsUpdates { get; private set; }

    public AccountRole Role { get; private set; } = AccountRole.User;
    public bool IsBlocked { get; private set; }

    public List<Profile> Profiles { get; private set; } = [];

    public Profile? OwnProfile => Profiles.FirstOrDefault(p => p.IsOwner);

    public void RecordLogin(DateTimeOffset now, bool isAdmin)
    {
        LastLoginAt = now;
        Role = isAdmin ? AccountRole.Admin : AccountRole.User;
    }

    public void SetWantsUpdates(bool value) => WantsUpdates = value;
    public void Block() => IsBlocked = true;
    public void Unblock() => IsBlocked = false;

    public Profile AddProfile(string firstName, string avatar, int? birthYear, bool nameMayBeShown, DateTimeOffset now,
        bool showcaseVisible = true)
    {
        var isOwner = OwnProfile is null;
        var profile = new Profile(Id, firstName, avatar, birthYear, nameMayBeShown, isOwner, now);
        profile.SetShowcaseVisible(showcaseVisible);
        Profiles.Add(profile);
        return profile;
    }
}

public enum AccountRole
{
    User = 0,
    Admin = 1,
}
