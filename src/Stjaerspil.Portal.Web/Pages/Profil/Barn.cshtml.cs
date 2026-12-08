using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Profil;

/// <summary>Den voksne tilføjer en børneprofil.</summary>
[Authorize]
[AdultOnly]
public sealed class BarnModel(ProfileService profiles) : ProfileFormModel
{
    public override bool IsChild => true;

    [BindProperty(SupportsGet = true, Name = "foerste")]
    public string? FirstParam { get; set; }

    public bool First => FirstParam == "1";

    public string SkipUrl => ReturnUrl ?? "/";
    public string BackUrl => WithReturn("/profil/vaelg");

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        if (!(await profiles.GetProfilesAsync(accountId, ct)).Any(p => p.IsOwner)) return Redirect(WithReturn("/profil/ny"));
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!Validate()) return Page();
        var accountId = User.GetAccountId()!.Value;
        try
        {
            var result = await profiles.AddChildProfileAsync(accountId, FirstName!.Trim(), Avatar!, BirthYear, NameMayBeShown, ct, ShowcaseVisible);
            switch (result.Status)
            {
                case AddChildStatus.NoOwnProfile:
                    return Redirect(WithReturn("/profil/ny"));
                case AddChildStatus.LimitReached:
                    Error = $"Du kan højst have {ProfileService.MaxChildren} børneprofiler.";
                    return Page();
                default:
                    return Redirect(WithReturn("/profil/vaelg"));
            }
        }
        catch (ArgumentException)
        {
            Error = "Tjek navn, figur og fødselsår.";
            return Page();
        }
    }
}
