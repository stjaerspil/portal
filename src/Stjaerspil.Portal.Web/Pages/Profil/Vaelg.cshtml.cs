using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Profil;

/// <summary>Vælg hvilken profil der spiller på denne enhed. Huskes i 6 måneder; ingen ny login.</summary>
[Authorize]
public sealed class VaelgModel(ProfileService profiles, PortalCookies cookies, CurrentUser user) : PortalPageModel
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
        if (await profiles.GetProfileAsync(accountId, profileId, ct) is not { } chosen) return Redirect(WithReturn("/profil/vaelg"));
        // Fra et barn til den voksne kræver et voksen-spørgsmål (børn på 7-8 kan ikke læse det).
        if (chosen.IsOwner && await user.GetActiveProfileAsync(ct) is not { IsOwner: true })
            return Redirect(WithReturn("/profil/voksen"));
        cookies.SetActiveProfile(Response, accountId, profileId);
        // Et barn sendes ikke videre til en voksen-side (fx Min side), kun tilbage til spillet eller forsiden.
        if (!chosen.IsOwner && !ReturnsToGame) return Redirect("/");
        return RedirectToReturnOr("/");
    }

    public string AddChildUrl => WithReturn("/profil/barn");

    /// <summary>"Tilføj et barn" kun når den voksne selv er aktiv (ellers ender et barn i voksen-tjekket).</summary>
    public bool CanAddChild => Profiles.Any(p => p.IsOwner && p.Id == ActiveId);

    public string BackUrl => ReturnsToGame ? ReturnUrl! : "/";
}
