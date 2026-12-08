using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Profil;

/// <summary>Ret en af kontoens profiler (den voksnes egen eller et barns).</summary>
[Authorize]
[AdultOnly]
public sealed class RetModel(ProfileService profiles) : ProfileFormModel
{
    private bool _isChild;
    public override bool IsChild => _isChild;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        var profile = await profiles.GetProfileAsync(User.GetAccountId()!.Value, id, ct);
        if (profile is null) return Redirect("/min-side");
        _isChild = !profile.IsOwner;
        FirstName = profile.FirstName;
        Avatar = profile.Avatar;
        BirthYear = profile.BirthYear;
        NameMayBeShown = profile.NameMayBeShown;
        ShowcaseVisible = profile.ShowcaseVisible;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        var profile = await profiles.GetProfileAsync(accountId, id, ct);
        if (profile is null) return Redirect("/min-side");
        _isChild = !profile.IsOwner;
        if (!Validate()) return Page();
        try
        {
            await profiles.UpdateProfileAsync(accountId, id, FirstName!.Trim(), Avatar!, BirthYear, NameMayBeShown, ct, ShowcaseVisible);
            return Redirect("/min-side?besked=gemt");
        }
        catch (ArgumentException)
        {
            Error = "Tjek navn, figur og fødselsår.";
            return Page();
        }
    }
}
