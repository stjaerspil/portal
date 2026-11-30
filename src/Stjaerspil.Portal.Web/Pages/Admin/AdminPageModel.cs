using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>
/// Admin-sider: kræver admin-rollen (mobilnummer i Login:AdminPhones) og at den voksnes egen profil er aktiv,
/// så et barn på den voksnes telefon ikke kommer ind.
/// </summary>
[Authorize(Roles = PortalClaims.AdminRole)]
[AdultOnly]
public abstract class AdminPageModel : PageModel
{
    public override async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        Response.Headers.CacheControl = "private, no-store";
        await next();
    }
}
