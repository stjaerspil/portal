using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.LogInd;

[EnableRateLimiting(AuthSetup.LoginRateLimit)]
public sealed class KodeModel(LoginService login, ProfileService profiles, PortalCookies cookies, IOptions<LoginOptions> options, TimeProvider clock) : PageModel
{
    [BindProperty] public string? Code { get; set; }
    public string MaskedPhone { get; private set; } = "";
    public string? Error { get; private set; }
    public bool Dead { get; private set; }
    public string NewCodeUrl { get; private set; } = "/log-ind";

    public IActionResult OnGet()
    {
        if (cookies.GetPendingLogin(Request) is not { } pending) return Redirect("/log-ind");
        MaskedPhone = pending.MaskedPhone;
        NewCodeUrl = GameOrigins.WithReturn("/log-ind", pending.ReturnUrl);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (cookies.GetPendingLogin(Request) is not { } pending) return Redirect("/log-ind");
        MaskedPhone = pending.MaskedPhone;
        NewCodeUrl = GameOrigins.WithReturn("/log-ind", pending.ReturnUrl);

        var result = await login.VerifyCodeAsync(pending.CodeId, Code, pending.WantsUpdates, Request.Headers.UserAgent.ToString(), ct);
        switch (result.Status)
        {
            case VerifyCodeStatus.Ok:
                cookies.ClearPendingLogin(Response);
                var principal = PortalClaims.Create(result.AccountId!.Value, result.SessionId!.Value, result.IsAdmin);
                await HttpContext.SignInAsync(PortalClaims.Scheme, principal, new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = clock.GetUtcNow() + options.Value.SessionLifetime,
                });
                if (!result.HasOwnProfile) return Redirect(GameOrigins.WithReturn("/profil/ny", pending.ReturnUrl));

                var own = (await profiles.GetProfilesAsync(result.AccountId.Value, ct)).First(p => p.IsOwner);
                if (cookies.GetActiveProfileId(Request, result.AccountId.Value) is null)
                    cookies.SetActiveProfile(Response, result.AccountId.Value, own.Id);
                return Redirect(pending.ReturnUrl ?? "/");

            case VerifyCodeStatus.Wrong:
                Error = result.RemainingAttempts == 1
                    ? "Forkert kode. Du har 1 forsøg tilbage."
                    : $"Forkert kode. Du har {result.RemainingAttempts} forsøg tilbage.";
                return Page();

            case VerifyCodeStatus.TooManyAttempts:
                Dead = true;
                Error = "For mange forkerte forsøg. Få en ny kode.";
                return Page();

            case VerifyCodeStatus.Blocked:
                Dead = true;
                cookies.ClearPendingLogin(Response);
                Error = "Kontoen er spærret.";
                return Page();

            default:
                Dead = true;
                Error = "Koden er udløbet. Få en ny kode.";
                return Page();
        }
    }
}
