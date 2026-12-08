using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;

namespace Stjaerspil.Portal.Application.Play;

internal static class ProfileLock
{
    /// <summary>
    /// Kører under en rækkelås på profilen: gemninger fra samme spiller sker én ad gangen (lofter kan ikke snydes,
    /// og to samtidige "opret" giver ikke dubletter), og sletning af profil/konto venter eller vinder.
    /// Findes profilen ikke længere, køres intet, og <paramref name="gone"/> returneres.
    /// </summary>
    public static Task<T> RunAsync<T>(IPortalDbContext db, Guid profileId, T gone, Func<Task<T>> work, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(async () =>
        {
            // Et nyt forsøg må ikke arve halvfærdige ændringer fra det forrige.
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var exists = await db.Database
                .SqlQuery<Guid>($"SELECT \"Id\" AS \"Value\" FROM profiles WHERE \"Id\" = {profileId} FOR UPDATE")
                .ToListAsync(ct);
            if (exists.Count == 0) return gone;
            var result = await work();
            await tx.CommitAsync(ct);
            return result;
        });
    }
}
