using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages.AlleSpil;

/// <summary>"Minispil": de små spil på bykortet med link til hvert spil og dets side.</summary>
public sealed class MiniModel(FrontPageGames games) : PageModel
{
    public IReadOnlyList<GameInfo> Games { get; } = [.. GameCatalog.ForOverview(games.Get()).Where(g => g.IsMini)];

    public IActionResult OnGet() => Games.Count == 0 ? NotFound() : Page();
}
