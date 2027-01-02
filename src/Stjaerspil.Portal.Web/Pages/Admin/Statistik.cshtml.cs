using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Domain.Play;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>Hvad der bliver spillet: starter, spilletid og enheder pr. spil og pr. dag, med og uden login.</summary>
public sealed class StatistikModel(VisitService visits) : AdminPageModel
{
    public static readonly IReadOnlyList<(int Days, string Name)> Periods = [(1, "I dag"), (7, "7 dage"), (30, "30 dage"), (90, "90 dage")];

    private static readonly IReadOnlyList<GameInfo> Known =
        [.. GameCatalog.All.Concat(GameCatalog.Upcoming).Where(g => !g.IsInsideAnother && g.Status != GameStatus.ComingSoon)];

    [BindProperty(SupportsGet = true, Name = "dage")]
    public int Days { get; set; } = 7;

    [BindProperty(SupportsGet = true, Name = "platform")]
    public string? Chosen { get; set; }

    public PlatformNav Nav => new($"/admin/statistik?dage={Days}", Chosen);

    /// <summary>Kun hjemmesiden kan tælle enheder og login.</summary>
    public bool HasDevices => !Platform.IsApp(Chosen);

    public VisitReport Report { get; private set; } = null!;

    /// <summary>Kendte spil, som ingen har åbnet i perioden.</summary>
    public IReadOnlyList<string> NotPlayed { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        if (Periods.All(p => p.Days != Days)) Days = 7;
        Chosen = PlatformNav.Known(Chosen);
        Report = await visits.ReportAsync(Days, Chosen, ct);
        var played = Report.Games.Select(g => g.Game).ToHashSet();
        NotPlayed = [.. Known.Where(g => !played.Contains(g.Id)).Select(g => g.Title)];
    }

    public static string GameName(string? id) => id is null ? "–" : Known.FirstOrDefault(g => g.Id == id)?.Title ?? id;

    /// <summary>Fx "45 sek.", "12 min." eller "3 t. 5 min.".</summary>
    public static string Duration(long seconds) => seconds switch
    {
        < 60 => $"{seconds} sek.",
        < 3600 => $"{seconds / 60} min.",
        _ => $"{seconds / 3600} t. {seconds % 3600 / 60} min.",
    };
}
