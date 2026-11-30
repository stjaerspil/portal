using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Application.Content;

/// <summary>Hvem spørger: den aktive profil (og dens konto), og om den voksne selv er admin.</summary>
public sealed record Viewer(Guid AccountId, Guid ProfileId, bool IsAdmin);

/// <summary>Det spillet sender: type, titel, JSON-data og evt. et billede som data-URL.</summary>
public sealed record ContentInput(string? Type, string? Title, JsonElement? Data, string? Preview);

public sealed record Creator(Guid ProfileId, string Avatar, string? Name);

public sealed record ContentView(
    Guid Id, string Game, string Type, string Title, ContentStatus Status, bool Mine, Creator? Creator,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, bool HasPreview, string? Data, string? ReviewNote);

public enum SaveStatus { Saved, Invalid, TooMany, NotFound }

public sealed record SaveResult(SaveStatus Status, ContentView? Item = null, string? Error = null);

/// <summary>
/// Fælles indholdslager for spillene. Synlighed: godkendt indhold for alle i samme spil, eget indhold uanset status,
/// og admin ser alt. Alt nyt og ændret skal godkendes; admin får besked på SMS.
/// </summary>
public sealed partial class ContentService(
    IPortalDbContext db, AdminNoticeService notices, IOptions<ContentOptions> options, TimeProvider clock,
    ILogger<ContentService> logger)
{
    public const int MaxListItems = 100;

    public async Task<IReadOnlyList<ContentView>> ListAsync(string game, string? type, Viewer? viewer, CancellationToken ct)
    {
        var query = Visible(viewer).Where(c => c.Game == game);
        if (type is not null) query = query.Where(c => c.Type == type);
        return await Project(query.OrderByDescending(c => c.CreatedAt).Take(MaxListItems), viewer, withData: false)
            .ToListAsync(ct);
    }

    public Task<ContentView?> GetAsync(string? game, Guid id, Viewer? viewer, CancellationToken ct)
    {
        var query = Visible(viewer).Where(c => c.Id == id);
        if (game is not null) query = query.Where(c => c.Game == game);
        return Project(query, viewer, withData: true).FirstOrDefaultAsync(ct);
    }

    /// <summary>Billedet, hvis indholdet er synligt for den der spørger.</summary>
    public async Task<(string ContentType, byte[] Bytes)?> GetPreviewAsync(Guid id, Viewer? viewer, CancellationToken ct)
    {
        var row = await Visible(viewer).Where(c => c.Id == id && c.Preview != null)
            .Select(c => new { c.PreviewType, c.Preview }).FirstOrDefaultAsync(ct);
        return row is null ? null : (row.PreviewType!, row.Preview!);
    }

    /// <summary>Billede til Min side: alt hvad kontoens spillere har lavet.</summary>
    public async Task<(string ContentType, byte[] Bytes)?> GetPreviewForAccountAsync(Guid accountId, Guid id, CancellationToken ct)
    {
        var row = await db.ContentItems.Where(c => c.Id == id && c.AccountId == accountId && c.Preview != null)
            .Select(c => new { c.PreviewType, c.Preview }).FirstOrDefaultAsync(ct);
        return row is null ? null : (row.PreviewType!, row.Preview!);
    }

    public async Task<SaveResult> CreateAsync(string game, Viewer viewer, ContentInput input, CancellationToken ct)
    {
        if (Validate(input, requireType: true) is { } error) return new(SaveStatus.Invalid, Error: error);
        ContentPreview.TryParseDataUrl(input.Preview, out var preview);

        var saved = await InProfileLockAsync(viewer.ProfileId, async now =>
        {
            var dayAgo = now.AddDays(-1);
            if (await db.ContentItems.CountAsync(c => c.ProfileId == viewer.ProfileId && c.CreatedAt > dayAgo, ct)
                >= options.Value.MaxNewPerProfilePerDay)
                return new SaveResult(SaveStatus.TooMany, Error: "Du har gemt mange ting i dag. Prøv igen i morgen.");

            var item = new ContentItem(game, input.Type!, viewer.ProfileId, viewer.AccountId, input.Title!,
                input.Data!.Value.GetRawText(), preview, now);
            db.ContentItems.Add(item);
            await db.SaveChangesAsync(ct);
            LogCreated(item.Id, game, item.Type);
            return new SaveResult(SaveStatus.Saved, new ContentView(item.Id, game, item.Type, item.Title, item.Status,
                true, null, now, now, false, null, null));
        }, ct);
        if (saved.Status != SaveStatus.Saved) return saved;

        await NotifyAsync(ct);
        return new(SaveStatus.Saved, await GetAsync(game, saved.Item!.Id, viewer, ct));
    }

    /// <summary>Skaberen retter sit eget indhold. Det skal godkendes igen. Tæller med i døgnloftet (mod endeløse omskrivninger).</summary>
    public async Task<SaveResult> UpdateAsync(string game, Guid id, Viewer viewer, ContentInput input, CancellationToken ct)
    {
        if (Validate(input, requireType: false) is { } error) return new(SaveStatus.Invalid, Error: error);
        ContentPreview.TryParseDataUrl(input.Preview, out var preview);

        var saved = await InProfileLockAsync(viewer.ProfileId, async now =>
        {
            // Lås rækken, så en samtidig godkendelse ikke kan ende som "godkendt" med de nye, usete data.
            var item = await db.ContentItems
                .FromSql($"SELECT * FROM content_items WHERE \"Id\" = {id} FOR UPDATE")
                .FirstOrDefaultAsync(c => c.Game == game && c.ProfileId == viewer.ProfileId, ct);
            if (item is null) return new SaveResult(SaveStatus.NotFound);
            var dayAgo = now.AddDays(-1);
            if (await db.ContentItems.CountAsync(c => c.ProfileId == viewer.ProfileId && c.UpdatedAt > dayAgo, ct)
                >= options.Value.MaxNewPerProfilePerDay * 2)
                return new SaveResult(SaveStatus.TooMany, Error: "Du har gemt mange gange i dag. Prøv igen i morgen.");

            item.Change(input.Title!, input.Data!.Value.GetRawText(), preview, now);
            await db.SaveChangesAsync(ct);
            return new SaveResult(SaveStatus.Saved);
        }, ct);
        if (saved.Status != SaveStatus.Saved) return saved;

        await NotifyAsync(ct);
        return new(SaveStatus.Saved, await GetAsync(game, id, viewer, ct));
    }

    /// <summary>
    /// Kører under en rækkelås på profilen: gemninger fra samme spiller sker én ad gangen (loftet kan ikke snydes),
    /// og sletning af profil/konto (som låser de samme rækker) venter eller vinder. Findes profilen ikke længere, gemmes intet.
    /// </summary>
    private async Task<SaveResult> InProfileLockAsync(Guid profileId, Func<DateTimeOffset, Task<SaveResult>> work, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var tracked = db.ContentItems.Local.ToList();
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                var exists = await db.Database
                    .SqlQuery<Guid>($"SELECT \"Id\" AS \"Value\" FROM profiles WHERE \"Id\" = {profileId} FOR UPDATE")
                    .ToListAsync(ct);
                if (exists.Count == 0) return new SaveResult(SaveStatus.NotFound);
                var result = await work(clock.GetUtcNow());
                await tx.CommitAsync(ct);
                return result;
            }
            catch
            {
                foreach (var e in db.ContentItems.Local.Except(tracked).ToList()) db.ContentItems.Entry(e).State = EntityState.Detached;
                throw;
            }
        });
    }

    /// <summary>Skaberen sletter (eller trækker tilbage) sit eget indhold fra spillet.</summary>
    public async Task<bool> DeleteOwnAsync(string game, Guid id, Viewer viewer, CancellationToken ct) =>
        await db.ContentItems.Where(c => c.Id == id && c.Game == game && c.ProfileId == viewer.ProfileId)
            .ExecuteDeleteAsync(ct) > 0;

    /// <summary>Den voksne sletter noget, som en af kontoens profiler har lavet (fra Min side).</summary>
    public async Task<bool> DeleteForAccountAsync(Guid accountId, Guid id, CancellationToken ct) =>
        await db.ContentItems.Where(c => c.Id == id && c.AccountId == accountId).ExecuteDeleteAsync(ct) > 0;

    /// <summary>Alt kontoens profiler har lavet, til Min side.</summary>
    public async Task<IReadOnlyList<ContentView>> ListForAccountAsync(Guid accountId, CancellationToken ct) =>
        await Project(db.ContentItems.Where(c => c.AccountId == accountId).OrderByDescending(c => c.CreatedAt).Take(500),
            null, withData: false).ToListAsync(ct);

    private IQueryable<ContentItem> Visible(Viewer? viewer)
    {
        if (viewer is { IsAdmin: true }) return db.ContentItems;
        if (viewer is null) return db.ContentItems.Where(c => c.Status == ContentStatus.Approved);
        var profileId = viewer.ProfileId;
        return db.ContentItems.Where(c => c.Status == ContentStatus.Approved || c.ProfileId == profileId);
    }

    private IQueryable<ContentView> Project(IQueryable<ContentItem> query, Viewer? viewer, bool withData)
    {
        Guid? me = viewer?.ProfileId;
        return from c in query
               join p in db.Profiles on c.ProfileId equals p.Id into creators
               from p in creators.DefaultIfEmpty()
               select new ContentView(
                   c.Id, c.Game, c.Type, c.Title, c.Status,
                   me != null && c.ProfileId == me,
                   // Eget indhold: det nuværende navn. Andres: kun navnet admin godkendte, og kun hvis det stadig må vises.
                   p == null ? null : new Creator(p.Id, p.Avatar,
                       !p.NameMayBeShown ? null : me != null && c.ProfileId == me ? p.FirstName : c.ApprovedCreatorName),
                   c.CreatedAt, c.UpdatedAt, c.Preview != null,
                   withData ? c.Data : null,
                   me != null && c.ProfileId == me ? c.ReviewNote : null);
    }

    private static string? Validate(ContentInput input, bool requireType)
    {
        if (requireType && !ContentItem.IsValidKey(input.Type, ContentItem.MaxTypeLength))
            return "type skal være små bogstaver, tal og bindestreg (højst 32 tegn).";
        var title = input.Title?.Trim() ?? "";
        if (title.Length is 0 or > ContentItem.MaxTitleLength || title.Any(char.IsControl) || !IsWellFormed(title))
            return $"title skal være 1-{ContentItem.MaxTitleLength} tegn.";
        if (input.Data is not { } data || data.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return "data mangler.";
        if (System.Text.Encoding.UTF8.GetByteCount(data.GetRawText()) > ContentItem.MaxDataBytes)
            return $"data må højst fylde {ContentItem.MaxDataBytes / 1024} KB.";
        if (input.Preview is not null && !ContentPreview.TryParseDataUrl(input.Preview, out _))
            return $"preview skal være en data-URL med PNG, JPEG eller WebP på højst {ContentItem.MaxPreviewBytes / 1024} KB.";
        return null;
    }

    /// <summary>Ingen enlige surrogat-tegn (de kan ikke gemmes som UTF-8).</summary>
    private static bool IsWellFormed(string s)
    {
        for (var i = 0; i < s.Length; i++)
        {
            if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { i++; continue; }
            if (char.IsSurrogate(s[i])) return false;
        }
        return true;
    }

    private async Task NotifyAsync(CancellationToken ct)
    {
        try
        {
            await notices.NotifyPendingAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Indholdet er gemt; en fejlet admin-SMS må ikke give spilleren en fejl.
            LogNoticeFailed(ex.Message);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Nyt indhold {Id} i {Game}/{Type} venter på godkendelse")]
    private partial void LogCreated(Guid id, string game, string type);

    [LoggerMessage(Level = LogLevel.Error, Message = "Admin-SMS om ventende indhold fejlede: {Reason}")]
    private partial void LogNoticeFailed(string reason);
}
