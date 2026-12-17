using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages;

/// <summary>Sider der kan sende brugeren tilbage til et spil (eller en portal-side) via ?tilbage=...</summary>
public abstract class PortalPageModel : PageModel
{
    [BindProperty(SupportsGet = true, Name = "tilbage")]
    public string? Tilbage { get; set; }

    /// <summary>Den validerede tilbage-adresse, eller null.</summary>
    public string? ReturnUrl => HttpContext.RequestServices.GetRequiredService<GameOrigins>().SafeReturnUrl(Tilbage);

    /// <summary>Er tilbage-adressen et spil (/spil/&lt;navn&gt;/...) og ikke en anden side på portalen?</summary>
    public bool ReturnsToGame => ReturnUrl?.StartsWith("/spil/", StringComparison.Ordinal) == true;

    protected string WithReturn(string path) => GameOrigins.WithReturn(path, ReturnUrl);

    protected IActionResult RedirectToReturnOr(string fallback) => Redirect(ReturnUrl ?? fallback);
}
