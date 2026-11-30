using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Profil;

[Authorize]
public sealed class NyModel(ProfileService profiles, PortalCookies cookies) : PageModel
{
    [BindProperty] public string? FirstName { get; set; }
    [BindProperty] public string? Avatar { get; set; }
    [BindProperty] public int? BirthYear { get; set; }
    [BindProperty] public bool NameMayBeShown { get; set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        if ((await profiles.GetProfilesAsync(accountId, ct)).Any(p => p.IsOwner)) return Redirect("/");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        var name = FirstName?.Trim() ?? "";
        if (name.Length is 0 or > Profile.MaxNameLength) Error = "Skriv et navn.";
        else if (!Avatars.IsValid(Avatar)) Error = "Vælg en figur.";
        if (Error is not null) return Page();

        try
        {
            var profile = await profiles.CreateOwnProfileAsync(accountId, name, Avatar!, BirthYear, NameMayBeShown, ct);
            cookies.SetActiveProfile(Response, accountId, profile.Id);
            return Redirect("/");
        }
        catch (ArgumentException)
        {
            Error = "Tjek navn, figur og fødselsår.";
            return Page();
        }
    }
}
