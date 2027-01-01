using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application.Abstractions;

namespace Stjaerspil.Portal.Application.Login;

public sealed record ActiveSession(Guid SessionId, Guid AccountId, bool IsAdmin);

/// <summary>
/// Tjekker at et login stadig gælder (ikke logget ud, ikke udløbet, kontoen ikke spærret/slettet).
/// Admin-rollen udledes af den aktuelle konfiguration, så fjernes et nummer, mister det rollen med det samme.
/// </summary>
public sealed class SessionService(IPortalDbContext db, IOptions<LoginOptions> options, TimeProvider clock)
{
    public async Task<ActiveSession?> ValidateAsync(Guid sessionId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var row = await db.LoginSessions
            .Where(s => s.Id == sessionId)
            .Join(db.Accounts, s => s.AccountId, a => a.Id, (s, a) => new { Session = s, a.IsBlocked, a.Phone })
            .FirstOrDefaultAsync(ct);

        if (row is null || row.IsBlocked || !row.Session.IsActive(now))
            return null;

        if (row.Session.Touch(now))
            await db.SaveChangesAsync(ct);

        return new(row.Session.Id, row.Session.AccountId, options.Value.IsAdminPhone(row.Phone));
    }

    /// <summary>Er loginet væk, fordi hele kontoen er slettet? Falsk, når det er udløbet, logget ud eller spærret, og når det ikke vides.</summary>
    public Task<bool> EndedByAccountDeletionAsync(Guid sessionId, CancellationToken ct) =>
        db.DeletedSessions.AnyAsync(s => s.Id == sessionId, ct);

    public async Task RevokeAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await db.LoginSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is null) return;
        session.Revoke(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Log ud på alle enheder (fx hvis en telefon er mistet).</summary>
    public Task RevokeAllAsync(Guid accountId, CancellationToken ct) =>
        db.LoginSessions.Where(s => s.AccountId == accountId).ExecuteDeleteAsync(ct);
}
