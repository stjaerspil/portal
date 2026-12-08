using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;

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
        Guid accountId, string firstName, string avatar, int? birthYear, bool nameMayBeShown, CancellationToken ct,
        bool showcaseVisible = true)
    {
        var account = await db.Accounts.Include(a => a.Profiles).FirstAsync(a => a.Id == accountId, ct);
        if (account.OwnProfile is { } existing)
            return existing;

        var profile = account.AddProfile(firstName, avatar, birthYear, nameMayBeShown, clock.GetUtcNow(), showcaseVisible);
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

    public const int MaxChildren = 10;

    /// <summary>Tilføjer en børneprofil. Kræver at kontoen har sin egen profil.</summary>
    /// <remarks>Kontorækken låses (FOR UPDATE), så samtidige indsendelser ikke kan komme over grænsen.</remarks>
    public async Task<AddChildResult> AddChildProfileAsync(
        Guid accountId, string firstName, string avatar, int? birthYear, bool nameMayBeShown, CancellationToken ct,
        bool showcaseVisible = true)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlAsync($"SELECT 1 FROM accounts WHERE \"Id\" = {accountId} FOR UPDATE", ct);
            var account = await db.Accounts.Include(a => a.Profiles).FirstAsync(a => a.Id == accountId, ct);
            if (account.OwnProfile is null)
                return new AddChildResult(AddChildStatus.NoOwnProfile, null);
            if (account.Profiles.Count(p => !p.IsOwner) >= MaxChildren)
                return new AddChildResult(AddChildStatus.LimitReached, null);

            var profile = account.AddProfile(firstName, avatar, birthYear, nameMayBeShown, clock.GetUtcNow(), showcaseVisible);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new AddChildResult(AddChildStatus.Added, profile);
        });
    }

    /// <summary>
    /// Retter navn, figur, fødselsår, "navn må vises" og "det jeg bygger må ses" (null = uændret). Kun kontoens egne profiler.
    /// </summary>
    public async Task<bool> UpdateProfileAsync(
        Guid accountId, Guid profileId, string firstName, string avatar, int? birthYear, bool nameMayBeShown, CancellationToken ct,
        bool? showcaseVisible = null)
    {
        var profile = await GetProfileAsync(accountId, profileId, ct);
        if (profile is null) return false;
        profile.Update(firstName, avatar, birthYear, nameMayBeShown, clock.GetUtcNow());
        if (showcaseVisible is { } visible) profile.SetShowcaseVisible(visible);
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Sletter en børneprofil. Den voksnes egen profil slettes kun sammen med kontoen.
    /// Barnets ikke-godkendte indhold slettes; godkendt indhold bliver liggende uden navn (stadig under kontoen).
    /// </summary>
    public async Task<bool> DeleteChildAsync(Guid accountId, Guid profileId, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var locked = await db.Database
                .SqlQuery<Guid>($"SELECT \"Id\" AS \"Value\" FROM profiles WHERE \"Id\" = {profileId} AND \"AccountId\" = {accountId} AND NOT \"IsOwner\" FOR UPDATE")
                .ToListAsync(ct);
            if (locked.Count == 0) return false;
            await db.ContentItems.Where(c => c.ProfileId == profileId && c.Status != ContentStatus.Approved).ExecuteDeleteAsync(ct);
            await db.Profiles.Where(p => p.Id == profileId).ExecuteDeleteAsync(ct);
            await tx.CommitAsync(ct);
            return true;
        });
    }
}

public enum AddChildStatus { Added, NoOwnProfile, LimitReached }

public sealed record AddChildResult(AddChildStatus Status, Profile? Profile);
