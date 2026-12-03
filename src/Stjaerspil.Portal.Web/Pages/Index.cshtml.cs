using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Web.Auth;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages;

public sealed class IndexModel(CurrentUser user, FrontPageGames games) : PageModel
{
    public bool IsLoggedIn => user.IsLoggedIn;

    /// <summary>Spillene på kortet (fra konfigurationen).</summary>
    public IReadOnlyList<GameLink> Games { get; } = games.Get();

    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true, Name = "besked")]
    public string? Message { get; set; }

    public bool AccountDeleted => Message == "konto-slettet" && !IsLoggedIn;
}
