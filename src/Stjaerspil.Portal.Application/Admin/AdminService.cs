using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Login;

namespace Stjaerspil.Portal.Application.Admin;

public sealed record QueueItem(
    Guid Id, string Game, string Type, string Title, ContentStatus Status, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    bool HasPreview, int DataBytes, string? CreatorName, string? CreatorAvatar, bool? CreatorIsAdult, string? ReviewNote,
    bool CreatorNameShown = false)
{
    /// <summary>Navnet andre spillere vil se, hvis det godkendes.</summary>
    public string? ShownName => CreatorNameShown ? CreatorName : null;
}

public sealed record AccountRow(
    Guid Id, string MaskedPhone, DateTimeOffset CreatedAt, DateTimeOffset? LastLoginAt, bool IsBlocked, bool IsAdmin,
    IReadOnlyList<string> ProfileNames, int ContentCount);

public sealed record SmsUsageRow(SmsKind Kind, SmsStatus Status, int Last24Hours, int Last30Days);

public sealed record SmsUsage(int SentLast24Hours, int DailyLimit, IReadOnlyList<SmsUsageRow> Rows);

public enum ReviewAction { Approve, Reject, Hide }

public enum ReviewResult { Done, Changed, Gone }

/// <summary>Admin: godkendelseskø, brugere (spær/ophæv) og SMS-forbrug. Kaldes kun fra sider med admin-rollen.</summary>
public sealed partial class AdminService(
    IPortalDbContext db, IOptions<LoginOptions> login, TimeProvider clock, ILogger<AdminService> logger)
{
    public async Task<IReadOnlyList<QueueItem>> ListContentAsync(ContentStatus status, int take, CancellationToken ct)
    {
        var query = db.ContentItems.Where(c => c.Status == status);
        // Køen: ældste først (de har ventet længst). Andre lister: nyeste først.
        query = status == ContentStatus.Pending ? query.OrderBy(c => c.UpdatedAt) : query.OrderByDescending(c => c.ReviewedAt);
        return await (from c in query.Take(take)
                      join p in db.Profiles on c.ProfileId equals p.Id into creators
                      from p in creators.DefaultIfEmpty()
                      select new QueueItem(c.Id, c.Game, c.Type, c.Title, c.Status, c.CreatedAt, c.UpdatedAt,
                          c.Preview != null, c.Data.Length, p == null ? null : p.FirstName, p == null ? null : p.Avatar,
                          p == null ? null : p.IsOwner, c.ReviewNote, p != null && p.NameMayBeShown))
            .ToListAsync(ct);
    }

    public Task<int> CountPendingAsync(CancellationToken ct) =>
        db.ContentItems.CountAsync(c => c.Status == ContentStatus.Pending, ct);

    public async Task<(QueueItem Item, string Data)?> GetContentAsync(Guid id, CancellationToken ct)
    {
        var item = await ListByIdAsync(id, ct);
        if (item is null) return null;
        var data = await db.ContentItems.Where(c => c.Id == id).Select(c => c.Data).FirstAsync(ct);
        return (item, data);
    }

    private Task<QueueItem?> ListByIdAsync(Guid id, CancellationToken ct) =>
        (from c in db.ContentItems.Where(c => c.Id == id)
         join p in db.Profiles on c.ProfileId equals p.Id into creators
         from p in creators.DefaultIfEmpty()
         select new QueueItem(c.Id, c.Game, c.Type, c.Title, c.Status, c.CreatedAt, c.UpdatedAt,
             c.Preview != null, c.Data.Length, p == null ? null : p.FirstName, p == null ? null : p.Avatar,
             p == null ? null : p.IsOwner, c.ReviewNote, p != null && p.NameMayBeShown))
        .FirstOrDefaultAsync(ct);

    public async Task<(string ContentType, byte[] Bytes)?> GetPreviewAsync(Guid id, CancellationToken ct)
    {
        var row = await db.ContentItems.Where(c => c.Id == id && c.Preview != null)
            .Select(c => new { c.PreviewType, c.Preview }).FirstOrDefaultAsync(ct);
        return row is null ? null : (row.PreviewType!, row.Preview!);
    }

    /// <summary>
    /// Godkend, afvis eller skjul. Kun hvis indholdet ikke er ændret siden admin så det (UpdatedAt),
    /// så en ny udgave ikke bliver godkendt uset.
    /// </summary>
    /// <param name="seenName">Det navn (der vises for andre), som admin så i køen. Er det ændret siden, godkendes intet.</param>
    public async Task<ReviewResult> ReviewAsync(Guid id, long seenVersion, ReviewAction action, string? note, CancellationToken ct,
        string? seenName = null)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        var result = await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Lås rækken, så skaberen ikke kan nå at rette den mellem tjek og gem.
            var item = await db.ContentItems
                .FromSql($"SELECT * FROM content_items WHERE \"Id\" = {id} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
            if (item is null) return ReviewResult.Gone;
            // Kun fra den status admin så: godkend/afvis fra "venter", skjul fra "godkendt". Ellers har nogen nået det først.
            var expected = action == ReviewAction.Hide ? ContentStatus.Approved : ContentStatus.Pending;
            if (item.Status != expected || Version(item.UpdatedAt) != seenVersion) return ReviewResult.Changed;
            var now = clock.GetUtcNow();
            switch (action)
            {
                case ReviewAction.Approve:
                    // Navnet, som admin ser i køen lige nu, er det andre spillere får at se.
                    var shown = await db.Profiles.Where(p => p.Id == item.ProfileId && p.NameMayBeShown)
                        .Select(p => p.FirstName).FirstOrDefaultAsync(ct);
                    if (!string.Equals(shown, string.IsNullOrEmpty(seenName) ? null : seenName, StringComparison.Ordinal))
                        return ReviewResult.Changed;
                    item.Approve(now, shown);
                    break;
                case ReviewAction.Reject: item.Reject(note, now); break;
                default: item.Hide(note, now); break;
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return ReviewResult.Done;
        });
        if (result == ReviewResult.Done) LogReviewed(id, action.ToString());
        return result;
    }

    /// <summary>Udgaven af indholdet, som admin så (PostgreSQL gemmer mikrosekunder).</summary>
    public static long Version(DateTimeOffset updatedAt) => updatedAt.UtcTicks / 10;

    public async Task<IReadOnlyList<AccountRow>> ListAccountsAsync(string? phoneSearch, CancellationToken ct)
    {
        var query = db.Accounts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(phoneSearch))
        {
            if (!PhoneNumber.TryParse(phoneSearch, out var phone)) return [];
            query = query.Where(a => a.Phone == phone.Value);
        }
        var rows = await query.OrderByDescending(a => a.LastLoginAt ?? a.CreatedAt).Take(100)
            .Select(a => new
            {
                a.Id, a.Phone, a.CreatedAt, a.LastLoginAt, a.IsBlocked,
                Names = a.Profiles.OrderByDescending(p => p.IsOwner).ThenBy(p => p.CreatedAt).Select(p => p.FirstName).ToList(),
                Content = db.ContentItems.Count(c => c.AccountId == a.Id),
            })
            .ToListAsync(ct);
        return [.. rows.Select(r => new AccountRow(r.Id, PhoneNumber.Parse(r.Phone).Masked, r.CreatedAt, r.LastLoginAt,
            r.IsBlocked, login.Value.IsAdminPhone(r.Phone), r.Names, r.Content))];
    }

    /// <summary>Spær eller ophæv. En spærret konto logges ud på alle enheder med det samme (sessionen tjekkes ved hver forespørgsel).</summary>
    public async Task<bool> SetBlockedAsync(Guid accountId, bool blocked, CancellationToken ct)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == accountId, ct);
        if (account is null) return false;
        if (blocked && login.Value.IsAdminPhone(account.Phone)) return false; // en admin kan ikke spærre en admin
        if (blocked)
        {
            account.Block();
            // Log ud på alle enheder for altid, så en ophævelse ikke vækker gamle (evt. stjålne) logins.
            await db.LoginSessions.Where(s => s.AccountId == accountId).ExecuteDeleteAsync(ct);
        }
        else account.Unblock();
        await db.SaveChangesAsync(ct);
        LogBlocked(PhoneNumber.Parse(account.Phone).Masked, blocked);
        return true;
    }

    public async Task<SmsUsage> SmsUsageAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var dayAgo = now.AddDays(-1);
        var monthAgo = now.AddDays(-30);
        var rows = await db.SmsMessages.Where(m => m.CreatedAt > monthAgo)
            .GroupBy(m => new { m.Kind, m.Status })
            .Select(g => new
            {
                g.Key.Kind, g.Key.Status,
                Day = g.Count(m => m.CreatedAt > dayAgo),
                Month = g.Count(),
            })
            .ToListAsync(ct);
        var sentDay = rows.Where(r => r.Status is SmsStatus.Sent or SmsStatus.Pending).Sum(r => r.Day);
        return new(sentDay, login.Value.MaxSmsPerDay,
            [.. rows.OrderBy(r => r.Kind).ThenBy(r => r.Status).Select(r => new SmsUsageRow(r.Kind, r.Status, r.Day, r.Month))]);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Admin: indhold {Id} -> {Action}")]
    private partial void LogReviewed(Guid id, string action);

    [LoggerMessage(Level = LogLevel.Information, Message = "Admin: konto {Phone} spærret={Blocked}")]
    private partial void LogBlocked(string phone, bool blocked);
}
