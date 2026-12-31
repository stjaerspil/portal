using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Application.Content;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Application.Play;

/// <summary>Det spillet sender: vinduets JSON-data og evt. et billede som data-URL.</summary>
public sealed record ShowcaseInput(JsonElement? Data, string? Preview);

/// <param name="Visible">Kan andre spillere se det lige nu? Falsk hvis den voksne har slået det fra, eller admin har skjult det.</param>
public sealed record ShowcaseView(
    Guid Id, bool Mine, Creator Creator, DateTimeOffset UpdatedAt, bool HasPreview, bool Visible, string? Data);

public enum ShowcaseStatus { Saved, Invalid, TooMany, Gone }

public sealed record ShowcaseResult(ShowcaseStatus Status, ShowcaseView? Item = null, string? Error = null);

public enum GreetingStatus { Sent, Invalid, NotFound, Own, AlreadyToday, TooMany }

/// <param name="FromShowcaseId">Afsenderens eget vindue i samme spil, hvis det er synligt (til genbesøg).</param>
public sealed record GreetingView(Guid Id, string Code, Creator From, Guid? FromShowcaseId, DateTimeOffset CreatedAt);

public sealed record ShowcaseAdminRow(
    Guid Id, string Game, string CreatorName, string CreatorAvatar, bool CreatorIsAdult, bool AllowedByAdult,
    bool Hidden, bool HasPreview, DateTimeOffset UpdatedAt, int DataBytes);

/// <summary>
/// Vinduer (en profils offentlige udgave i et spil, fx gården) og hilsner til dem.
/// Synlighed: et vindue ses af alle i samme spil, når den voksne tillader det på profilen, og admin ikke har skjult det.
/// Ejeren ser altid sit eget. Der er ingen godkendelse: vinduet har ingen titel og ingen fri tekst, og andre spillere
/// ser kun figuren (og navnet, hvis admin tidligere har godkendt netop det navn på noget indhold).
/// </summary>
public sealed class ShowcaseService(IPortalDbContext db, IOptions<PlayOptions> options, TimeProvider clock)
{
    public const int MaxListItems = 200;

    public async Task<IReadOnlyList<ShowcaseView>> ListAsync(string game, Viewer? viewer, CancellationToken ct) =>
        await Project(Visible(viewer).Where(s => s.Game == game).OrderByDescending(s => s.UpdatedAt).Take(MaxListItems),
            viewer?.ProfileId, withData: false).ToListAsync(ct);

    public Task<ShowcaseView?> GetAsync(string game, Guid id, Viewer? viewer, CancellationToken ct) =>
        Project(Visible(viewer).Where(s => s.Game == game && s.Id == id), viewer?.ProfileId, withData: true)
            .FirstOrDefaultAsync(ct);

    /// <summary>Spillerens eget vindue i spillet (også når det er skjult for andre).</summary>
    public Task<ShowcaseView?> GetMineAsync(string game, Viewer viewer, CancellationToken ct) =>
        Project(db.Showcases.Where(s => s.Game == game && s.ProfileId == viewer.ProfileId), viewer.ProfileId, withData: true)
            .FirstOrDefaultAsync(ct);

    /// <summary>Billedet, hvis vinduet er synligt for den der spørger.</summary>
    public async Task<(string ContentType, byte[] Bytes)?> GetPreviewAsync(Guid id, Viewer? viewer, CancellationToken ct)
    {
        var row = await Visible(viewer).Where(s => s.Id == id && s.Preview != null)
            .Select(s => new { s.PreviewType, s.Preview }).FirstOrDefaultAsync(ct);
        return row is null ? null : (row.PreviewType!, row.Preview!);
    }

    /// <summary>Gemmer spillerens vindue i spillet (opretter eller overskriver). Synligt med det samme, hvis den voksne tillader det.</summary>
    public async Task<ShowcaseResult> SaveAsync(string game, Viewer viewer, ShowcaseInput input, CancellationToken ct)
    {
        if (input.Data is not { } json || json.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return new(ShowcaseStatus.Invalid, Error: "data mangler.");
        var raw = json.GetRawText();
        if (System.Text.Encoding.UTF8.GetByteCount(raw) > Showcase.MaxDataBytes)
            return new(ShowcaseStatus.Invalid, Error: $"data må højst fylde {Showcase.MaxDataBytes / 1024} KB.");
        ContentPreview? preview = null;
        if (input.Preview is not null && !ContentPreview.TryParseDataUrl(input.Preview, out preview))
            return new(ShowcaseStatus.Invalid,
                Error: $"preview skal være en data-URL med PNG, JPEG eller WebP på højst {ContentItem.MaxPreviewBytes / 1024} KB.");

        var saved = await ProfileLock.RunAsync(db, viewer.ProfileId, new ShowcaseResult(ShowcaseStatus.Gone), async () =>
        {
            var now = clock.GetUtcNow();
            var showcase = await db.Showcases.FirstOrDefaultAsync(s => s.Game == game && s.ProfileId == viewer.ProfileId, ct);
            if (showcase is null)
            {
                showcase = new Showcase(game, viewer.ProfileId, now);
                db.Showcases.Add(showcase);
            }
            if (!showcase.TryChange(raw, preview, now))
                return new ShowcaseResult(ShowcaseStatus.TooMany, Error: "Du har gemt mange gange i dag. Prøv igen i morgen.");
            await db.SaveChangesAsync(ct);
            return new ShowcaseResult(ShowcaseStatus.Saved);
        }, ct);
        if (saved.Status != ShowcaseStatus.Saved) return saved;
        return new(ShowcaseStatus.Saved, await GetMineAsync(game, viewer, ct));
    }

    /// <summary>Spilleren fjerner sit eget vindue (og hilsnerne til det).</summary>
    public async Task<bool> DeleteMineAsync(string game, Viewer viewer, CancellationToken ct) =>
        await db.Showcases.Where(s => s.Game == game && s.ProfileId == viewer.ProfileId).ExecuteDeleteAsync(ct) > 0;

    /// <summary>
    /// Sletter gårde, som den voksne har slået fra, at andre må se. Spillet sender dem ikke mere (stjaerspil/games#591), og slås
    /// det til igen, sender det gården på ny. En gård med hilsner bliver, til de er hentet eller udløbet, for barnet får noget for dem.
    /// Det, admin har skjult, bliver også: ellers kunne det komme synligt tilbage. Kun gårde: de andre spil sender stadig det skjulte.
    /// </summary>
    public Task<int> DeleteHiddenFarmsAsync(CancellationToken ct) =>
        db.Showcases.Where(s => s.Game == "gaard" && s.HiddenAt == null
            && db.Profiles.Any(p => p.Id == s.ProfileId && !p.ShowcaseVisible)
            && !db.Greetings.Any(g => g.ShowcaseId == s.Id)).ExecuteDeleteAsync(ct);

    /// <summary>
    /// Sender en hilsen (en fast kode) til en andens synlige vindue. Højst
    /// <see cref="PlayOptions.MaxGreetingsPerShowcasePerDay"/> pr. vindue pr. dansk døgn, og aldrig to af samme art.
    /// </summary>
    public async Task<GreetingStatus> SendGreetingAsync(string game, Guid showcaseId, Viewer viewer, string? code, CancellationToken ct)
    {
        if (!Greeting.IsValidCode(code)) return GreetingStatus.Invalid;
        var owner = await Visible(viewer).Where(s => s.Game == game && s.Id == showcaseId)
            .Select(s => (Guid?)s.ProfileId).FirstOrDefaultAsync(ct);
        if (owner is null) return GreetingStatus.NotFound;
        if (owner == viewer.ProfileId) return GreetingStatus.Own;

        return await ProfileLock.RunAsync(db, viewer.ProfileId, GreetingStatus.NotFound, async () =>
        {
            var now = clock.GetUtcNow();
            var today = DanishDay.Of(now);
            var kind = Greeting.KindOf(code!);
            var sentHere = await db.Greetings
                .Where(g => g.SenderProfileId == viewer.ProfileId && g.ShowcaseId == showcaseId && g.Day == today)
                .Select(g => g.Kind).ToListAsync(ct);
            if (sentHere.Count >= options.Value.MaxGreetingsPerShowcasePerDay || sentHere.Contains(kind))
                return GreetingStatus.AlreadyToday;
            if (await db.Greetings.CountAsync(g => g.SenderProfileId == viewer.ProfileId && g.Day == today, ct)
                >= options.Value.MaxGreetingsPerSenderPerDay)
                return GreetingStatus.TooMany;
            // Vinduet kan være slettet i mellemtiden: så er der ingen at hilse på.
            if (!await db.Showcases.AnyAsync(s => s.Id == showcaseId, ct)) return GreetingStatus.NotFound;

            db.Greetings.Add(new Greeting(game, showcaseId, viewer.ProfileId, code!, now));
            await db.SaveChangesAsync(ct);
            return GreetingStatus.Sent;
        }, ct);
    }

    /// <summary>
    /// Hilsner til spillerens eget vindue i spillet, ældste først. Med <paramref name="after"/> (id'et på den sidste
    /// hilsen spillet har behandlet) kun de nyere. Kendes id'et ikke længere, kommer alle (højst 14 dage gamle).
    /// </summary>
    public async Task<IReadOnlyList<GreetingView>> ReceivedGreetingsAsync(string game, Viewer viewer, Guid? after, CancellationToken ct)
    {
        var mine = await db.Showcases.Where(s => s.Game == game && s.ProfileId == viewer.ProfileId)
            .Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct);
        if (mine is not { } showcaseId) return [];

        var cutoff = clock.GetUtcNow().AddDays(-Greeting.RetentionDays);
        var query = db.Greetings.Where(g => g.ShowcaseId == showcaseId && g.CreatedAt >= cutoff);
        if (after is { } afterId)
        {
            var last = await db.Greetings.Where(g => g.Id == afterId && g.ShowcaseId == showcaseId)
                .Select(g => (DateTimeOffset?)g.CreatedAt).FirstOrDefaultAsync(ct);
            if (last is { } t)
                query = query.Where(g => g.CreatedAt > t || (g.CreatedAt == t && g.Id > afterId));
        }

        return await (from g in query.OrderBy(g => g.CreatedAt).ThenBy(g => g.Id).Take(MaxListItems)
                      join p in db.Profiles on g.SenderProfileId equals p.Id
                      orderby g.CreatedAt, g.Id
                      select new GreetingView(g.Id, g.Code,
                          new Creator(p.Id, p.Avatar, !p.NameMayBeShown ? null
                              : db.ContentItems
                                  .Where(c => c.ProfileId == p.Id && c.Status == ContentStatus.Approved && c.ApprovedCreatorName == p.FirstName)
                                  .Select(c => c.ApprovedCreatorName).FirstOrDefault()),
                          db.Showcases
                              .Where(s => s.Game == game && s.ProfileId == p.Id && s.HiddenAt == null && p.ShowcaseVisible)
                              .Select(s => (Guid?)s.Id).FirstOrDefault(),
                          g.CreatedAt))
            .ToListAsync(ct);
    }

    // Admin (kaldes kun fra sider med admin-rollen).

    public async Task<IReadOnlyList<ShowcaseAdminRow>> ListForAdminAsync(int take, CancellationToken ct) =>
        await (from s in db.Showcases.OrderByDescending(s => s.UpdatedAt).Take(take)
               join p in db.Profiles on s.ProfileId equals p.Id
               orderby s.UpdatedAt descending
               select new ShowcaseAdminRow(s.Id, s.Game, p.FirstName, p.Avatar, p.IsOwner, p.ShowcaseVisible,
                   s.HiddenAt != null, s.Preview != null, s.UpdatedAt, s.Data.Length))
            .ToListAsync(ct);

    public async Task<bool> SetHiddenAsync(Guid id, bool hidden, CancellationToken ct)
    {
        var showcase = await db.Showcases.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (showcase is null) return false;
        if (hidden) showcase.Hide(clock.GetUtcNow());
        else showcase.Unhide();
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<(string ContentType, byte[] Bytes)?> GetPreviewForAdminAsync(Guid id, CancellationToken ct)
    {
        var row = await db.Showcases.Where(s => s.Id == id && s.Preview != null)
            .Select(s => new { s.PreviewType, s.Preview }).FirstOrDefaultAsync(ct);
        return row is null ? null : (row.PreviewType!, row.Preview!);
    }

    /// <summary>Synlige vinduer, plus spillerens eget uanset hvad.</summary>
    private IQueryable<Showcase> Visible(Viewer? viewer)
    {
        Guid? me = viewer?.ProfileId;
        return db.Showcases.Where(s =>
            (me != null && s.ProfileId == me)
            || (s.HiddenAt == null && db.Profiles.Any(p => p.Id == s.ProfileId && p.ShowcaseVisible)));
    }

    private IQueryable<ShowcaseView> Project(IQueryable<Showcase> query, Guid? me, bool withData) =>
        from s in query
        join p in db.Profiles on s.ProfileId equals p.Id
        orderby s.UpdatedAt descending
        select new ShowcaseView(
            s.Id,
            me != null && s.ProfileId == me,
            // Eget vindue: det nuværende navn. Andres: kun et navn admin har godkendt (på noget indhold), og kun hvis det må vises.
            new Creator(p.Id, p.Avatar, !p.NameMayBeShown ? null
                : me != null && s.ProfileId == me ? p.FirstName
                : db.ContentItems
                    .Where(c => c.ProfileId == p.Id && c.Status == ContentStatus.Approved && c.ApprovedCreatorName == p.FirstName)
                    .Select(c => c.ApprovedCreatorName).FirstOrDefault()),
            s.UpdatedAt,
            s.Preview != null,
            s.HiddenAt == null && p.ShowcaseVisible,
            withData ? s.Data : null);
}
