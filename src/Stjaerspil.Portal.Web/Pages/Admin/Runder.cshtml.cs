using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>Spillede runder de seneste 30 dage pr. spil og bane: antal, enheder, spillere, median, p90 og pokaler.</summary>
public sealed class RunderModel(RoundService rounds) : AdminPageModel
{
    public const int Days = 30;

    [BindProperty(SupportsGet = true, Name = "platform")]
    public string? Chosen { get; set; }

    public PlatformNav Nav => new("/admin/runder", Chosen);

    /// <summary>Kun hjemmesiden kan tælle enheder og spillere.</summary>
    public bool HasDevices => !Platform.IsApp(Chosen);

    public IReadOnlyList<RoundStats> Stats { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        Chosen = PlatformNav.Known(Chosen);
        Stats = await rounds.StatsAsync(Days, Chosen, ct);
    }

    public static string TrophyText(IReadOnlyDictionary<string, int> trophies) =>
        trophies.Count == 0 ? "–" : string.Join(", ", trophies.OrderBy(t => t.Key).Select(t => $"{TrophyName(t.Key)} {t.Value}"));

    /// <summary>Pokalens navn på dansk; spillene sender "soelv" uden ø.</summary>
    public static string TrophyName(string key) => key switch
    {
        "" => "ingen",
        "soelv" => "sølv",
        _ => key,
    };
}
