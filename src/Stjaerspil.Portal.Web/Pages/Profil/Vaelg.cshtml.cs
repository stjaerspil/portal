using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Profil;

/// <summary>Vælg hvilken profil der spiller på denne enhed. Huskes i 6 måneder; ingen ny login.</summary>
[Authorize]
public sealed class VaelgModel(ProfileService profiles, PortalCookies cookies) : PortalPageModel
{
    public List<Profile> Profiles { get; private set; } = [];
    public Guid? ActiveId { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        Profiles = await profiles.GetProfilesAsync(accountId, ct);
        if (Profiles.Count == 0) return Redirect(WithReturn("/profil/ny"));
        ActiveId = cookies.GetActiveProfileId(Request, accountId) ?? Profiles.FirstOrDefault(p => p.IsOwner)?.Id;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid profileId, CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        if (await profiles.GetProfileAsync(accountId, profileId, ct) is null) return Redirect(WithReturn("/profil/vaelg"));
        cookies.SetActiveProfile(Response, accountId, profileId);
        return RedirectToReturnOr("/");
    }

    public string AddChildUrl => WithReturn("/profil/barn");
}
