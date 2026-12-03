using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Menu;

/// <summary>Det menuen viser: hvem der spiller, og hvilke punkter der er.</summary>
public sealed record MenuModel(bool IsLoggedIn, Profile? Profile, bool ShowAdmin, string Path)
{
    /// <summary>Et punkt vises ikke på den side, det selv peger på.</summary>
    public bool IsHere(string href) => Path.StartsWith(href, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Burgermenuen øverst til højre. Den samme på forsiden og på alle undersider.</summary>
public sealed class MenuViewComponent(CurrentUser user) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var profile = await user.GetActiveProfileAsync(HttpContext.RequestAborted);
        // Admin-punktet vises kun når den voksnes egen profil er aktiv.
        var showAdmin = user.IsAdmin && profile is { IsOwner: true };
        return View(new MenuModel(user.IsLoggedIn, profile, showAdmin, HttpContext.Request.Path.Value ?? "/"));
    }
}
