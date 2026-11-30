using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages;

public sealed class IndexModel(CurrentUser user, FrontPageGames games) : PageModel
{
    public bool IsLoggedIn => user.IsLoggedIn;
    public Profile? Profile { get; private set; }

    /// <summary>Spillene på kortet (fra konfigurationen).</summary>
    public IReadOnlyList<GameLink> Games { get; } = games.Get();

    /// <summary>Admin-knappen vises kun når den voksnes egen profil er aktiv.</summary>
    public bool ShowAdmin => user.IsAdmin && Profile is { IsOwner: true };

    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true, Name = "besked")]
    public string? Message { get; set; }

    public bool AccountDeleted => Message == "konto-slettet" && !IsLoggedIn;

    public async Task OnGetAsync(CancellationToken ct) => Profile = await user.GetActiveProfileAsync(ct);
}
