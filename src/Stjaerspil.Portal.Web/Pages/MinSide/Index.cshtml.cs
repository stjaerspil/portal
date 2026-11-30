using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Application.Content;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.MinSide;

/// <summary>Den voksnes side: mobilnummer (skjult), nyheder til/fra, profiler (ret/slet) og sletning af konto.</summary>
[Authorize]
[AdultOnly]
public sealed class IndexModel(AccountService accounts, ContentService content) : PageModel
{
    public string MaskedPhone { get; private set; } = "";
    public bool WantsUpdates { get; private set; }
    public List<Profile> Profiles { get; private set; } = [];
    public IReadOnlyList<ContentView> Items { get; private set; } = [];

    public static string StatusText(Stjaerspil.Portal.Domain.Content.ContentStatus status) => status switch
    {
        Stjaerspil.Portal.Domain.Content.ContentStatus.Approved => "Godkendt",
        Stjaerspil.Portal.Domain.Content.ContentStatus.Rejected => "Ikke godkendt",
        Stjaerspil.Portal.Domain.Content.ContentStatus.Hidden => "Skjult",
        _ => "Venter på godkendelse",
    };

    public string ProfileName(Guid? profileId) =>
        Profiles.FirstOrDefault(p => p.Id == profileId)?.FirstName ?? "(slettet spiller)";

    [BindProperty(SupportsGet = true, Name = "besked")]
    public string? Message { get; set; }

    public string? MessageText => Message switch
    {
        "gemt" => "Gemt.",
        "slettet" => "Profilen er slettet.",
        "indhold-slettet" => "Det er slettet.",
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
        Items = await content.ListForAccountAsync(account.Id, ct);
        return Page();
    }

    /// <summary>Slet (eller træk tilbage) noget, som en af kontoens spillere har lavet.</summary>
    public async Task<IActionResult> OnPostDeleteContentAsync(Guid id, CancellationToken ct)
    {
        await content.DeleteForAccountAsync(User.GetAccountId()!.Value, id, ct);
        return Redirect("/min-side?besked=indhold-slettet");
    }

    /// <summary>Billede af noget kontoens spillere har lavet (uanset status), til oversigten.</summary>
    public async Task<IActionResult> OnGetBilledeAsync(Guid id, CancellationToken ct)
    {
        Response.Headers.CacheControl = "private, no-store";
        return await content.GetPreviewForAccountAsync(User.GetAccountId()!.Value, id, ct) is { } p
            ? File(p.Bytes, p.ContentType)
            : NotFound();
    }

    public async Task<IActionResult> OnPostUpdatesAsync(bool wantsUpdates, CancellationToken ct)
    {
        await accounts.SetWantsUpdatesAsync(User.GetAccountId()!.Value, wantsUpdates, ct);
        return Redirect("/min-side?besked=gemt");
    }
}
