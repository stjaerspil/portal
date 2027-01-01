using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Application.Content;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Application.Play;

public enum RoundStatus { Saved, Invalid, TooSoon }

/// <param name="Level">Banen (0: spillet har ingen baner).</param>
/// <param name="Trophy">Pokalen, runden gav (fx "bronze"), eller null.</param>
/// <param name="DeviceId">Et tilfældigt id, spillet har lavet på enheden.</param>
public sealed record RoundInput(int Level, long Points, string? Trophy, Guid? DeviceId);

/// <summary>Statistik for én bane i ét spil i en periode.</summary>
/// <param name="Devices">Forskellige enheder (runder uden enheds-id tæller ikke med).</param>
/// <param name="Players">Forskellige profiler (kun runder med login).</param>
/// <param name="Trophies">Antal runder pr. pokal; nøglen "" er runder uden pokal.</param>
public sealed record RoundStats(string Game, int Level, int Rounds, int Devices, int Players, long Median, long P90,
    IReadOnlyDictionary<string, int> Trophies);

/// <summary>
/// Spillede runder (/api/v1/rounds): hver færdig runde i et spil, også uden login, til statistik i admin. En enhed kan
/// højst sende én runde pr. <see cref="MinSecondsBetween"/> sekunder i samme spil, så en fejl i et spil ikke fylder
/// tabellen.
/// </summary>
public sealed class RoundService(IPortalDbContext db, TimeProvider clock)
{
    public const int MinSecondsBetween = 5;

    public async Task<RoundStatus> SubmitAsync(string game, RoundInput input, Viewer? viewer, CancellationToken ct)
    {
        if (!GameRound.IsValidLevel(input.Level) || !Score.IsValidPoints(input.Points) || !GameRound.IsValidTrophy(input.Trophy)
            || input.DeviceId == Guid.Empty)
            return RoundStatus.Invalid;
        var now = clock.GetUtcNow();
        if (input.DeviceId is { } device)
        {
            var since = now.AddSeconds(-MinSecondsBetween);
            if (await db.GameRounds.AnyAsync(r => r.DeviceId == device && r.Game == game && r.CreatedAt > since, ct))
                return RoundStatus.TooSoon;
        }
        db.GameRounds.Add(new GameRound(game, input.Level, input.Points, input.Trophy, input.DeviceId, viewer?.ProfileId, now));
        await db.SaveChangesAsync(ct);
        return RoundStatus.Saved;
    }

    /// <summary>
    /// En runde i appen, der sluttede for <paramref name="age"/> sekunder siden. Falsk, hvis tallene er ugyldige. Den samme runde igen er i orden
    /// og tæller ikke: så var det kun svaret, der blev væk. Der er ingen ventetid, for en kø må gerne tømmes på én gang.
    /// </summary>
    public async Task<bool> SubmitAppAsync(string game, Guid round, string platform, RoundInput input, int age, CancellationToken ct)
    {
        if (round == Guid.Empty || !Platform.IsApp(platform) || !GameRound.IsValidLevel(input.Level) || !Score.IsValidPoints(input.Points)
            || !GameRound.IsValidTrophy(input.Trophy) || !Platform.IsValidAge(age))
            return false;
        if (await db.GameRounds.AnyAsync(r => r.Id == round, ct)) return true;
        db.GameRounds.Add(GameRound.FromApp(round, game, platform, input.Level, input.Points, input.Trophy, clock.GetUtcNow().AddSeconds(-age)));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Den samme runde to gange på én gang: den anden nåede først.
            db.ChangeTracker.Clear();
            if (!await db.GameRounds.AnyAsync(r => r.Id == round, ct)) throw;
        }
        return true;
    }

    /// <summary>Statistik pr. spil og bane for runderne de seneste <paramref name="days"/> dage.</summary>
    /// <param name="platform">"web", "ipad" eller "iphone". Null: alle.</param>
    public async Task<IReadOnlyList<RoundStats>> StatsAsync(int days, string? platform, CancellationToken ct)
    {
        var since = clock.GetUtcNow().AddDays(-days);
        var rounds = await db.GameRounds.AsNoTracking().Where(r => r.CreatedAt >= since)
            .Where(r => platform == null || (r.Platform ?? Platform.Web) == platform)
            .Select(r => new { r.Game, r.Level, r.Points, r.Trophy, r.DeviceId, r.ProfileId })
            .ToListAsync(ct);
        return rounds
            .GroupBy(r => (r.Game, r.Level))
            .OrderBy(g => g.Key.Game, StringComparer.Ordinal).ThenBy(g => g.Key.Level)
            .Select(g =>
            {
                var points = g.Select(r => r.Points).Order().ToList();
                return new RoundStats(g.Key.Game, g.Key.Level, points.Count,
                    g.Where(r => r.DeviceId != null).Select(r => r.DeviceId).Distinct().Count(),
                    g.Where(r => r.ProfileId != null).Select(r => r.ProfileId).Distinct().Count(),
                    Percentile(points, 0.5), Percentile(points, 0.9),
                    g.GroupBy(r => r.Trophy ?? "").ToDictionary(t => t.Key, t => t.Count()));
            })
            .ToList();
    }

    /// <summary>Den mindste værdi, som mindst andelen <paramref name="p"/> af værdierne er mindre end eller lig med.</summary>
    public static long Percentile(IReadOnlyList<long> sorted, double p) =>
        sorted.Count == 0 ? 0 : sorted[Math.Clamp((int)Math.Ceiling(p * sorted.Count) - 1, 0, sorted.Count - 1)];
}
