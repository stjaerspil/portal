using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Application.Accounts;

/// <summary>Kontoen set fra "Min side": oplysninger, samtykke til nyheder og sletning.</summary>
public sealed partial class AccountService(IPortalDbContext db, TimeProvider clock, ILogger<AccountService> logger)
{
    public Task<Account?> GetAsync(Guid accountId, CancellationToken ct) =>
        db.Accounts.Include(a => a.Profiles).FirstOrDefaultAsync(a => a.Id == accountId, ct);

    public async Task SetWantsUpdatesAsync(Guid accountId, bool value, CancellationToken ct) =>
        await db.Accounts.Where(a => a.Id == accountId)
            .ExecuteUpdateAsync(u => u.SetProperty(a => a.WantsUpdates, value), ct);

    /// <summary>
    /// Sletter kontoen med det samme: mobilnummer, profiler (navn, figur, fødselsår) og logins på alle enheder.
    /// Nummeret fjernes også fra koder og SMS-log. Kun her skrives der i deleted_sessions: log ud, spærring og udløb er ikke en sletning.
    /// </summary>
    public async Task<bool> DeleteAccountAsync(Guid accountId, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var phone = await db.Accounts.Where(a => a.Id == accountId).Select(a => a.Phone).FirstOrDefaultAsync(ct);
            if (phone is null) return false;
            // Lås profilerne, så samtidige gemninger (som låser deres profil) venter og derefter ser, at profilen er væk.
            await db.Database.ExecuteSqlAsync($"SELECT 1 FROM profiles WHERE \"AccountId\" = {accountId} FOR UPDATE", ct);

            // Ét kald, så præcis de logins, der slettes her, huskes. De, der allerede var logget ud eller udløbet, huskes ikke.
            var now = clock.GetUtcNow();
            await db.Database.ExecuteSqlAsync($"""
                WITH gone AS (DELETE FROM login_sessions WHERE "AccountId" = {accountId} RETURNING "Id", "ExpiresAt", "RevokedAt")
                INSERT INTO deleted_sessions ("Id", "ExpiresAt")
                SELECT "Id", "ExpiresAt" FROM gone WHERE "RevokedAt" IS NULL AND "ExpiresAt" > {now}
                """, ct);
            // Godkendt indhold bliver liggende uden skaber (fremmednøglerne sættes til null); resten slettes.
            await db.ContentItems.Where(c => c.AccountId == accountId && c.Status != ContentStatus.Approved).ExecuteDeleteAsync(ct);
            // Nummeret fjernes fra koder og SMS-log, men rækkerne bliver (uden nummer) til RetentionService rydder dem,
            // så lofterne pr. IP og pr. dag stadig tæller. Ellers kunne "opret, slet, opret" omgå dem.
            await db.LoginCodes.Where(c => c.Phone == phone).ExecuteUpdateAsync(u => u.SetProperty(c => c.Phone, ""), ct);
            await db.SmsMessages.Where(m => m.Phone == phone).ExecuteUpdateAsync(u => u.SetProperty(m => m.Phone, ""), ct);
            await db.Profiles.Where(p => p.AccountId == accountId).ExecuteDeleteAsync(ct);
            await db.Accounts.Where(a => a.Id == accountId).ExecuteDeleteAsync(ct);
            await tx.CommitAsync(ct);
            LogDeleted(PhoneNumber.Parse(phone).Masked);
            return true;
        });
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Konto slettet: {Phone}")]
    private partial void LogDeleted(string phone);
}
