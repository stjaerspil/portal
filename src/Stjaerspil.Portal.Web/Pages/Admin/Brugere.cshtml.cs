using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Admin;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>Konti (seneste først, eller søg på mobilnummer). Spær og ophæv spærring.</summary>
public sealed class BrugereModel(AdminService admin) : AdminPageModel
{
    public IReadOnlyList<AccountRow> Accounts { get; private set; } = [];

    /// <summary>Søgning sendes som POST, så et fuldt mobilnummer ikke havner i adresser, historik eller proxy-logs.</summary>
    [BindProperty(Name = "q")]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true, Name = "besked")]
    public string? Message { get; set; }

    public string? MessageText => Message switch
    {
        "spaerret" => "Kontoen er spærret og logget ud overalt.",
        "aabnet" => "Spærringen er ophævet.",
        "fejl" => "Det kunne ikke lade sig gøre.",
        _ => null,
    };

    public async Task OnGetAsync(CancellationToken ct) =>
        Accounts = await admin.ListAccountsAsync(null, ct);

    public async Task<IActionResult> OnPostSearchAsync(CancellationToken ct)
    {
        Accounts = await admin.ListAccountsAsync(Search, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostBlockAsync(Guid id, bool blocked, CancellationToken ct)
    {
        var ok = await admin.SetBlockedAsync(id, blocked, ct);
        return Redirect("/admin/brugere?besked=" + (!ok ? "fejl" : blocked ? "spaerret" : "aabnet"));
    }
}
