using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Slet;

/// <summary>Trin 2 af sletning: den rigtige kode fra SMS'en sletter børneprofilen eller hele kontoen.</summary>
[Authorize]
[AdultOnly]
[EnableRateLimiting(AuthSetup.DeleteRateLimit)]
public sealed class KodeModel(
    LoginService login, AccountService accounts, ProfileService profiles, PortalCookies cookies) : PageModel
{
    [BindProperty] public string? Code { get; set; }

    /// <summary>Det siden viser: "konto" eller profil-id. Skal passe med den seneste kode, ellers slettes intet.</summary>
    [BindProperty] public string? Target { get; set; }

    public string ShownTarget { get; private set; } = "";
    public string? Error { get; private set; }
    public bool Dead { get; private set; }
    public bool DeletesAccount { get; private set; }
    public string? ChildName { get; private set; }

    private async Task<PortalCookies.PendingDelete?> LoadAsync(CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        if (cookies.GetPendingDelete(Request, accountId) is not { } pending) return null;
        DeletesAccount = pending.ProfileId is null;
        ShownTarget = pending.ProfileId?.ToString() ?? "konto";
        if (pending.ProfileId is { } id)
        {
            ChildName = (await profiles.GetProfileAsync(accountId, id, ct))?.FirstName;
            if (ChildName is null) return null;
        }
        return pending;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct) =>
        await LoadAsync(ct) is null ? Redirect("/min-side") : Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (await LoadAsync(ct) is not { } pending) return Redirect("/min-side");
        var accountId = pending.AccountId;
        if (Target != ShownTarget)
        {
            // Der er bedt om en ny kode til noget andet (fx i en anden fane). Vis siden igen for det, koden gælder.
            Error = "Siden er opdateret. Tjek hvad der slettes, og skriv koden igen.";
            return Page();
        }

        var result = await login.VerifyDeleteCodeAsync(pending.CodeId, accountId, Code, ct);
        switch (result.Status)
        {
            case VerifyCodeStatus.Ok:
                cookies.ClearPendingDelete(Response);
                if (pending.ProfileId is { } profileId)
                {
                    await profiles.DeleteChildAsync(accountId, profileId, ct);
                    if (cookies.GetActiveProfileId(Request, accountId) == profileId)
                        cookies.ClearActiveProfile(Response);
                    return Redirect("/min-side?besked=slettet");
                }

                await accounts.DeleteAccountAsync(accountId, ct);
                await HttpContext.SignOutAsync(PortalClaims.Scheme);
                cookies.ClearActiveProfile(Response);
                return Redirect("/?besked=konto-slettet");

            case VerifyCodeStatus.Wrong:
                Error = result.RemainingAttempts == 1
                    ? "Forkert kode. Du har 1 forsøg tilbage."
                    : $"Forkert kode. Du har {result.RemainingAttempts} forsøg tilbage.";
                return Page();

            case VerifyCodeStatus.TooManyAttempts:
                Dead = true;
                cookies.ClearPendingDelete(Response);
                Error = "For mange forkerte forsøg. Intet er slettet.";
                return Page();

            default:
                // Dobbeltklik: den første forespørgsel har allerede brugt koden og slettet.
                if (pending.ProfileId is { } gone && await profiles.GetProfileAsync(accountId, gone, ct) is null)
                    return Redirect("/min-side?besked=slettet");
                Dead = true;
                cookies.ClearPendingDelete(Response);
                Error = "Koden er udløbet. Intet er slettet.";
                return Page();
        }
    }
}
