using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.LogInd;

[EnableRateLimiting(AuthSetup.LoginRateLimit)]
public sealed class IndexModel(LoginService login, PortalCookies cookies) : PageModel
{
    [BindProperty] public string? Phone { get; set; }
    [BindProperty] public bool WantsUpdates { get; set; }
    public string? Error { get; private set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? Redirect("/") : Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var ip = IpKey.For(HttpContext.Connection.RemoteIpAddress);
        var result = await login.RequestCodeAsync(Phone, ip, ct);
        switch (result.Status)
        {
            case RequestCodeStatus.Sent:
                var masked = PhoneNumber.Parse(Phone!).Masked;
                cookies.SetPendingLogin(Response, new(result.CodeId!.Value, masked, WantsUpdates));
                return RedirectToPage("Kode");
            case RequestCodeStatus.InvalidPhone:
                Error = "Skriv et dansk mobilnummer med 8 cifre.";
                break;
            case RequestCodeStatus.TooManyRequests:
                Error = "Der er sendt for mange koder. Prøv igen om lidt.";
                break;
            default:
                Error = "Vi kunne ikke sende en SMS lige nu. Prøv igen senere.";
                break;
        }
        return Page();
    }
}
