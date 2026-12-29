using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Web.Api;
using Stjaerspil.Portal.Web.Developer;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages.AlleSpil;

/// <summary>"Alle spil": et kort pr. spil på bykortet med det nyeste først, så man kan finde et spil uden at lede i husene. De små spil deler ét kort.</summary>
public sealed class IndexModel(FrontPageGames games, DeveloperMode developer) : PageModel
{
    public IReadOnlyList<GameInfo> Games { get; } = GameCatalog.ForOverview(games.Get());

    public IReadOnlyList<GameInfo> Cards => GameCatalog.GroupMiniGames(Games);

    /// <summary>
    /// /alle-spil?handler=undervejs: sektionen med de spil, vi arbejder på. Hentes af js/alle-spil.js i en fane med developer mode; nøglen
    /// kommer i headeren som til <see cref="DeveloperApi"/>. Uden en gyldig nøgle er svaret tomt.
    /// </summary>
    public IActionResult OnGetUndervejs()
    {
        Response.Headers.CacheControl = "private, no-store";
        if (!developer.IsEnabled) return NotFound();
        return DeveloperApi.Renew(HttpContext, developer)
            ? Partial("_Undervejs", GameCatalog.ForUpcoming(games.Get(), DeveloperGames.All))
            : new EmptyResult();
    }
}
