using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Application.Content;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Application.Play;

/// <param name="Rank">Den bedste plads på en af spillets ranglister. Null, når profilen ikke står på nogen.</param>
/// <param name="Stars">Null, når spillet ikke har meldt stjerner.</param>
public sealed record GameStanding(string Game, int? Rank, int? Stars);

public enum StarStatus { Saved, Invalid, Gone }

/// <summary>Barnets stjerner og placeringer på tværs af spil, til siden "Mine stjerner".</summary>
public sealed class StarService(IPortalDbContext db, TimeProvider clock)
{
    public async Task<(StarStatus Status, int Stars)> SubmitAsync(string game, Viewer viewer, int stars, CancellationToken ct)
    {
        if (!StarCount.IsValid(stars)) return (StarStatus.Invalid, 0);
        var saved = await ProfileLock.RunAsync(db, viewer.ProfileId, (int?)null, async () =>
        {
            var now = clock.GetUtcNow();
            var count = await db.StarCounts.FirstOrDefaultAsync(s => s.ProfileId == viewer.ProfileId && s.Game == game, ct);
            if (count is null) db.StarCounts.Add(count = new StarCount(game, viewer.ProfileId, stars, now));
            else count.Raise(stars, now);
            await db.SaveChangesAsync(ct);
            return (int?)count.Stars;
        }, ct);
        return saved is { } total ? (StarStatus.Saved, total) : (StarStatus.Gone, 0);
    }

    /// <summary>Alle spil, hvor profilen har en plads eller stjerner. Pladsen regnes som i <see cref="ScoreService"/>: skjulte profiler tæller ikke med.</summary>
    public async Task<IReadOnlyList<GameStanding>> GetAsync(Guid profileId, CancellationToken ct)
    {
        var ranks = await db.Scores.Where(own => own.ProfileId == profileId)
            .Select(own => new
            {
                own.Game,
                Rank = 1 + db.Scores.Count(s => s.Game == own.Game && s.Level == own.Level && s.ProfileId != profileId
                    && db.Profiles.Any(p => p.Id == s.ProfileId && p.ShowcaseVisible)
                    && (s.Points > own.Points
                        || (s.Points == own.Points && s.AchievedAt < own.AchievedAt)
                        || (s.Points == own.Points && s.AchievedAt == own.AchievedAt && s.Id.CompareTo(own.Id) < 0))),
            }).ToListAsync(ct);
        var best = ranks.GroupBy(r => r.Game).ToDictionary(g => g.Key, g => g.Min(r => r.Rank));
        var stars = await db.StarCounts.Where(s => s.ProfileId == profileId).ToDictionaryAsync(s => s.Game, s => s.Stars, ct);
        return [.. best.Keys.Union(stars.Keys)
            .Select(game => new GameStanding(game, best.TryGetValue(game, out var r) ? r : null, stars.TryGetValue(game, out var n) ? n : null))];
    }
}
