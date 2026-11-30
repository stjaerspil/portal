using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.MinSide;

/// <summary>Den voksnes side: mobilnummer (skjult), nyheder til/fra, profiler (ret/slet) og sletning af konto.</summary>
[Authorize]
public sealed class IndexModel(AccountService accounts) : PageModel
{
    public string MaskedPhone { get; private set; } = "";
    public bool WantsUpdates { get; private set; }
    public List<Profile> Profiles { get; private set; } = [];

    [BindProperty(SupportsGet = true, Name = "besked")]
    public string? Message { get; set; }

    public string? MessageText => Message switch
    {
        "gemt" => "Gemt.",
        "slettet" => "Profilen er slettet.",
        _ => null,
    };

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var account = await accounts.GetAsync(User.GetAccountId()!.Value, ct);
        if (account is null) return Redirect("/log-ind");
        if (account.OwnProfile is null) return Redirect("/profil/ny");

        MaskedPhone = PhoneNumber.Parse(account.Phone).Masked;
        WantsUpdates = account.WantsUpdates;
        Profiles = [.. account.Profiles.OrderByDescending(p => p.IsOwner).ThenBy(p => p.CreatedAt)];
        return Page();
    }

    public async Task<IActionResult> OnPostUpdatesAsync(bool wantsUpdates, CancellationToken ct)
    {
        await accounts.SetWantsUpdatesAsync(User.GetAccountId()!.Value, wantsUpdates, ct);
        return Redirect("/min-side?besked=gemt");
    }
}
