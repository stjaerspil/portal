using Stjaerspil.Portal.Application.Play;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>Spillede runder de seneste 30 dage pr. spil og bane: antal, enheder, spillere, median, p90 og pokaler.</summary>
public sealed class RunderModel(RoundService rounds) : AdminPageModel
{
    public const int Days = 30;

    public IReadOnlyList<RoundStats> Stats { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct) => Stats = await rounds.StatsAsync(Days, ct);

    public static string TrophyText(IReadOnlyDictionary<string, int> trophies) =>
        trophies.Count == 0 ? "–" : string.Join(", ", trophies.OrderBy(t => t.Key).Select(t => $"{(t.Key == "" ? "ingen" : t.Key)} {t.Value}"));
}
