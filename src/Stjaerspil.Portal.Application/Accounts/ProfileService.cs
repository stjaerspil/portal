using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Application.Accounts;

public sealed class ProfileService(IPortalDbContext db, TimeProvider clock)
{
    public Task<List<Profile>> GetProfilesAsync(Guid accountId, CancellationToken ct) =>
        db.Profiles.Where(p => p.AccountId == accountId)
            .OrderByDescending(p => p.IsOwner).ThenBy(p => p.CreatedAt)
            .ToListAsync(ct);

    public Task<Profile?> GetProfileAsync(Guid accountId, Guid profileId, CancellationToken ct) =>
        db.Profiles.FirstOrDefaultAsync(p => p.AccountId == accountId && p.Id == profileId, ct);

    /// <summary>Opretter kontoens egen profil (første gang efter login). Returnerer den eksisterende, hvis der allerede er en.</summary>
    public async Task<Profile> CreateOwnProfileAsync(
        Guid accountId, string firstName, string avatar, int? birthYear, bool nameMayBeShown, CancellationToken ct)
    {
        var account = await db.Accounts.Include(a => a.Profiles).FirstAsync(a => a.Id == accountId, ct);
        if (account.OwnProfile is { } existing)
            return existing;

        var profile = account.AddProfile(firstName, avatar, birthYear, nameMayBeShown, clock.GetUtcNow());
        try
        {
            await db.SaveChangesAsync(ct);
            return profile;
        }
        catch (DbUpdateException)
        {
            // To samtidige indsendelser: den unikke indeks tillader kun én egen profil.
            account.Profiles.Remove(profile);
            db.Profiles.Entry(profile).State = EntityState.Detached;
            return await db.Profiles.FirstAsync(p => p.AccountId == accountId && p.IsOwner, ct);
        }
    }
}
