using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Profil;

/// <summary>Den voksnes egen profil, som oprettes ved første login.</summary>
[Authorize]
public sealed class NyModel(ProfileService profiles, PortalCookies cookies) : ProfileFormModel
{
    public override bool IsChild => false;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        if ((await profiles.GetProfilesAsync(accountId, ct)).Any(p => p.IsOwner)) return RedirectToReturnOr("/");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!Validate()) return Page();
        var accountId = User.GetAccountId()!.Value;
        try
        {
            var profile = await profiles.CreateOwnProfileAsync(accountId, FirstName!.Trim(), Avatar!, BirthYear, NameMayBeShown, ct, ShowcaseVisible);
            cookies.SetActiveProfile(Response, accountId, profile.Id);
            return Redirect(WithReturn("/profil/barn?foerste=1"));
        }
        catch (ArgumentException)
        {
            Error = "Tjek navn, figur og fødselsår.";
            return Page();
        }
    }
}
