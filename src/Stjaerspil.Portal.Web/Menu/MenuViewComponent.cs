using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;
using Stjaerspil.Portal.Web.Developer;

namespace Stjaerspil.Portal.Web.Menu;

/// <summary>Det menuen viser: hvem der spiller, og hvilke punkter der er.</summary>
public sealed record MenuModel(bool IsLoggedIn, Profile? Profile, bool ShowAdmin, string Path, bool ShowDeveloper)
{
    /// <summary>Et punkt vises ikke på den side, det selv peger på.</summary>
    public bool IsHere(string href) => Path.StartsWith(href, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Burgermenuen øverst til højre. Den samme på forsiden og på alle undersider.</summary>
public sealed class MenuViewComponent(CurrentUser user, DeveloperMode developer) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var profile = await user.GetActiveProfileAsync(HttpContext.RequestAborted);
        // Admin-punktet vises kun når den voksnes egen profil er aktiv.
        var showAdmin = user.IsAdmin && profile is { IsOwner: true };
        var path = HttpContext.Request.Path.Value ?? "/";
        // Developer mode hører til kortet, og kun når serveren har en kode.
        return View(new MenuModel(user.IsLoggedIn, profile, showAdmin, path, developer.IsEnabled && path == "/"));
    }
}
