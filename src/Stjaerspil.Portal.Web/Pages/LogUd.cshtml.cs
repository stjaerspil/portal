using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages;

/// <summary>Log ud: tilbagekalder sessionen i databasen, så cookien ikke virker nogen steder længere.</summary>
public sealed class LogUdModel(SessionService sessions, PortalCookies cookies) : PageModel
{
    public IActionResult OnGet() => Redirect("/");

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (User.GetSessionId() is { } sessionId)
            await sessions.RevokeAsync(sessionId, ct);
        await HttpContext.SignOutAsync(PortalClaims.Scheme);
        cookies.ClearActiveProfile(Response);
        return Redirect("/");
    }

    /// <summary>Log ud på alle enheder (fra Min side).</summary>
    public async Task<IActionResult> OnPostAlleAsync(CancellationToken ct)
    {
        if (User.GetAccountId() is { } accountId)
            await sessions.RevokeAllAsync(accountId, ct);
        await HttpContext.SignOutAsync(PortalClaims.Scheme);
        cookies.ClearActiveProfile(Response);
        return Redirect("/");
    }
}
