namespace Stjaerspil.Portal.Domain.Login;

/// <summary>Et login på én enhed. Gælder i en fast periode (6 måneder) og kan tilbagekaldes (log ud, spærring).</summary>
public sealed class LoginSession
{
    private LoginSession() { }

    public LoginSession(Guid accountId, TimeSpan lifetime, string? userAgent, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        AccountId = accountId;
        CreatedAt = now;
        LastSeenAt = now;
        ExpiresAt = now + lifetime;
        UserAgent = userAgent is { Length: > 200 } ? userAgent[..200] : userAgent;
    }

    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public string? UserAgent { get; private set; }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;

    /// <summary>Opdaterer højst én gang i timen, så hver forespørgsel ikke skriver til databasen.</summary>
    public bool Touch(DateTimeOffset now)
    {
        if (now - LastSeenAt < TimeSpan.FromHours(1)) return false;
        LastSeenAt = now;
        return true;
    }
}
