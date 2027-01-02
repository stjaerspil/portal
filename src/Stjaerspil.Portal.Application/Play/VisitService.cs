using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Application.Play;

/// <summary>Tal for ét spil i en periode.</summary>
/// <param name="Devices">Forskellige enheder. Kun hjemmesiden: appen sender aldrig et enhedsnummer.</param>
/// <param name="DevicesLoggedIn">De af enhederne, som har været logget ind mindst én gang i perioden.</param>
public sealed record VisitStats(string Game, int Visits, long Seconds, int Devices, int DevicesLoggedIn);

/// <summary>Tal for ét dansk døgn på tværs af spil. <paramref name="TopGame"/> er spillet med mest spilletid.</summary>
public sealed record VisitDay(DateOnly Day, int Visits, long Seconds, int Devices, string? TopGame);

/// <param name="Platforms">Hver platform for sig ("web", "ipad", "iphone" i <c>Game</c>), også når der er valgt én af dem.</param>
public sealed record VisitReport(VisitStats Total, IReadOnlyList<VisitStats> Games, IReadOnlyList<VisitDay> Days, IReadOnlyList<VisitStats> Platforms);

/// <summary>
/// Besøg i spillene (/api/v1/visits), også uden login. SDK'et melder besøget, når spillet åbnes, og derefter tiden med
/// jævne mellemrum.
/// </summary>
public sealed class VisitService(IPortalDbContext db, TimeProvider clock)
{
    /// <summary>Gemmer besøget første gang og hæver ellers tiden. Falsk, hvis tallene er ugyldige.</summary>
    public async Task<bool> ReportAsync(string game, Guid visit, Guid? device, int seconds, bool loggedIn, CancellationToken ct)
    {
        if (visit == Guid.Empty || device == Guid.Empty || !GameVisit.IsValidSeconds(seconds)) return false;
        await SaveAsync(new GameVisit(visit, game, device, loggedIn, seconds, clock.GetUtcNow()), ct);
        return true;
    }

    /// <summary>Et besøg i appen, der begyndte for <paramref name="age"/> sekunder siden. Falsk, hvis tallene er ugyldige.</summary>
    public async Task<bool> ReportAppAsync(string game, Guid visit, string platform, int seconds, int age, CancellationToken ct)
    {
        if (visit == Guid.Empty || !Platform.IsApp(platform) || !GameVisit.IsValidSeconds(seconds) || !Platform.IsValidAge(age)) return false;
        await SaveAsync(GameVisit.FromApp(visit, game, platform, seconds, clock.GetUtcNow().AddSeconds(-Math.Max(age, seconds))), ct);
        return true;
    }

    private async Task SaveAsync(GameVisit visit, CancellationToken ct)
    {
        if (await RaiseAsync(visit.Game, visit.Id, visit.Seconds, ct)) return;
        db.GameVisits.Add(visit);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // To meldinger om samme besøg på én gang: den anden nåede først, så her hæves kun tiden.
            db.ChangeTracker.Clear();
            if (!await RaiseAsync(visit.Game, visit.Id, visit.Seconds, ct)) throw;
        }
    }

    /// <summary>Meldinger kan komme i forkert rækkefølge, så tiden bliver aldrig mindre.</summary>
    private async Task<bool> RaiseAsync(string game, Guid visit, int seconds, CancellationToken ct)
    {
        var known = db.GameVisits.Where(v => v.Id == visit);
        // Se efter først: ellers kan en samtidig melding gemme besøget mellem de to kald, så tiden her går tabt.
        if (!await known.AnyAsync(ct)) return false;
        await known.Where(v => v.Game == game && v.Seconds < seconds)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.Seconds, seconds), ct);
        return true;
    }

    /// <summary>De seneste <paramref name="days"/> danske døgn, i dag medregnet.</summary>
    /// <param name="platform">"web", "ipad" eller "iphone". Null: alle.</param>
    public async Task<VisitReport> ReportAsync(int days, string? platform, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var first = DanishDay.Of(now).AddDays(1 - days);
        var since = now.AddDays(-days - 1);
        var rows = (await db.GameVisits.AsNoTracking().Where(v => v.StartedAt >= since)
                .Select(v => new Row(v.Game, v.DeviceId, v.LoggedIn, v.Seconds, v.StartedAt, v.Platform ?? Platform.Web)).ToListAsync(ct))
            .Select(r => (Row: r, Day: DanishDay.Of(r.StartedAt)))
            .Where(r => r.Day >= first)
            .ToList();
        var platforms = rows.ToLookup(r => r.Row.Platform, r => r.Row);
        if (platform is not null) rows = [.. rows.Where(r => r.Row.Platform == platform)];

        var games = rows.GroupBy(r => r.Row.Game).Select(g => Stats(g.Key, g.Select(r => r.Row)))
            .OrderByDescending(s => s.Seconds).ThenByDescending(s => s.Visits).ThenBy(s => s.Game, StringComparer.Ordinal)
            .ToList();
        var byDay = rows.ToLookup(r => r.Day, r => r.Row);
        var perDay = Enumerable.Range(0, days).Select(i => first.AddDays(days - 1 - i)).Select(day =>
        {
            var stats = Stats("", byDay[day]);
            var top = byDay[day].GroupBy(r => r.Game).OrderByDescending(g => g.Sum(r => (long)r.Seconds)).ThenByDescending(g => g.Count())
                .FirstOrDefault()?.Key;
            return new VisitDay(day, stats.Visits, stats.Seconds, stats.Devices, top);
        }).ToList();
        return new VisitReport(Stats("", rows.Select(r => r.Row)), games, perDay,
            [.. new[] { Platform.Web, Platform.IPad, Platform.IPhone }.Select(p => Stats(p, platforms[p]))]);
    }

    private static VisitStats Stats(string game, IEnumerable<Row> visits)
    {
        var list = visits.ToList();
        return new VisitStats(game, list.Count, list.Sum(r => (long)r.Seconds),
            list.Where(r => r.DeviceId != null).Select(r => r.DeviceId).Distinct().Count(),
            list.Where(r => r.DeviceId != null && r.LoggedIn).Select(r => r.DeviceId).Distinct().Count());
    }

    private sealed record Row(string Game, Guid? DeviceId, bool LoggedIn, int Seconds, DateTimeOffset StartedAt, string Platform);
}
