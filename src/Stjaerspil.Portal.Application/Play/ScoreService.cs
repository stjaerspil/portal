using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Application.Content;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Application.Play;

/// <param name="Rank">Pladsen på listen (1 = flest point).</param>
public sealed record ScoreView(int Rank, bool Mine, Creator Creator, long Points, DateTimeOffset AchievedAt);

/// <param name="Top">De bedste, højst <see cref="ScoreService.MaxTop"/>.</param>
/// <param name="Mine">Spillerens egen plads, også når den ikke er i toppen. Null uden login eller uden runder.</param>
public sealed record Leaderboard(IReadOnlyList<ScoreView> Top, ScoreView? Mine);

public enum ScoreStatus { Saved, Invalid, Gone }

/// <param name="NewBest">Slog runden spillerens hidtil bedste?</param>
public sealed record ScoreResult(ScoreStatus Status, long Best = 0, bool NewBest = false, int Rank = 0);

/// <summary>
/// Ranglister pr. spil og bane (level 0: hele spillet): hver profils bedste point. Alle kan se listen; andre spillere ser kun figuren (og navnet, hvis
/// admin tidligere har godkendt netop det navn på noget indhold), som i vinduerne. Har den voksne slået fra, at andre
/// må se, hvad profilen laver (samme valg som vinduerne), står profilen kun på sin egen liste.
/// </summary>
public sealed class ScoreService(IPortalDbContext db, TimeProvider clock)
{
    public const int MaxTop = 100;

    public async Task<ScoreResult> SubmitAsync(string game, Viewer viewer, long points, CancellationToken ct, int level = 0)
    {
        if (!Score.IsValidPoints(points) || !GameRound.IsValidLevel(level)) return new(ScoreStatus.Invalid);
        var saved = await ProfileLock.RunAsync(db, viewer.ProfileId, ((long, DateTimeOffset, bool)?)null, async () =>
        {
            var now = clock.GetUtcNow();
            var score = await db.Scores.FirstOrDefaultAsync(s => s.ProfileId == viewer.ProfileId && s.Game == game && s.Level == level, ct);
            bool newBest;
            if (score is null)
            {
                score = new Score(game, viewer.ProfileId, points, now, level);
                db.Scores.Add(score);
                newBest = true;
            }
            else newBest = score.Submit(points, now);
            await db.SaveChangesAsync(ct);
            return ((long, DateTimeOffset, bool)?)(score.Points, score.AchievedAt, newBest);
        }, ct);
        if (saved is not var (best, _, isNewBest)) return new(ScoreStatus.Gone);
        return new(ScoreStatus.Saved, best, isNewBest, await RankAsync(game, level, viewer.ProfileId, ct));
    }

    public async Task<Leaderboard> GetAsync(string game, Viewer? viewer, CancellationToken ct, int level = 0)
    {
        Guid? me = viewer?.ProfileId;
        var top = await Project(Visible(game, level, me).OrderByDescending(s => s.Points).ThenBy(s => s.AchievedAt).ThenBy(s => s.Id)
            .Take(MaxTop), me).ToListAsync(ct);
        var list = top.Select((v, i) => v with { Rank = i + 1 }).ToList();
        ScoreView? mine = list.FirstOrDefault(v => v.Mine);
        if (mine is null && me is { } id)
        {
            var own = await Project(db.Scores.Where(s => s.Game == game && s.Level == level && s.ProfileId == id), me).FirstOrDefaultAsync(ct);
            if (own is not null) mine = own with { Rank = await RankAsync(game, level, id, ct) };
        }
        return new(list, mine);
    }

    /// <summary>Pladsen for en profil: 1 + antallet af (synlige) andre foran den, i samme orden som listen.</summary>
    private async Task<int> RankAsync(string game, int level, Guid profileId, CancellationToken ct)
    {
        var own = await db.Scores.Where(s => s.Game == game && s.Level == level && s.ProfileId == profileId)
            .Select(s => new { s.Points, s.AchievedAt, s.Id }).FirstAsync(ct);
        return 1 + await Visible(game, level, profileId).CountAsync(s => s.ProfileId != profileId
            && (s.Points > own.Points
                || (s.Points == own.Points && s.AchievedAt < own.AchievedAt)
                || (s.Points == own.Points && s.AchievedAt == own.AchievedAt && s.Id.CompareTo(own.Id) < 0)), ct);
    }

    /// <summary>Listen som en spiller ser den: profiler, der må ses af andre, plus spillerens egen.</summary>
    private IQueryable<Score> Visible(string game, int level, Guid? me) =>
        db.Scores.Where(s => s.Game == game && s.Level == level
            && ((me != null && s.ProfileId == me) || db.Profiles.Any(p => p.Id == s.ProfileId && p.ShowcaseVisible)));

    private IQueryable<ScoreView> Project(IQueryable<Score> query, Guid? me) =>
        from s in query
        join p in db.Profiles on s.ProfileId equals p.Id
        select new ScoreView(0, me != null && s.ProfileId == me,
            // Egen plads: det nuværende navn. Andres: kun et navn admin har godkendt (på noget indhold), og kun hvis det må vises.
            new Creator(p.Id, p.Avatar, !p.NameMayBeShown ? null
                : me != null && s.ProfileId == me ? p.FirstName
                : db.ContentItems
                    .Where(c => c.ProfileId == p.Id && c.Status == ContentStatus.Approved && c.ApprovedCreatorName == p.FirstName)
                    .Select(c => c.ApprovedCreatorName).FirstOrDefault()),
            s.Points, s.AchievedAt);
}
