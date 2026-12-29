using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages.AlleSpil;

/// <summary>"Alle spil": et kort pr. spil på bykortet, så man kan finde et spil uden at lede i husene. De små spil deler ét kort.</summary>
public sealed class IndexModel(FrontPageGames games) : PageModel
{
    public IReadOnlyList<GameInfo> Games { get; } = GameCatalog.ForOverview(games.Get());

    public IReadOnlyList<GameInfo> Cards => GameCatalog.GroupMiniGames(Games);

    /// <summary>Spil, vi stadig arbejder på (sektionen "Undervejs").</summary>
    public IReadOnlyList<GameInfo> Upcoming { get; } = GameCatalog.ForUpcoming(games.Get());
}
