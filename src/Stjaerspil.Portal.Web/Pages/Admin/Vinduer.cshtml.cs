using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Play;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>Vinduer (fx gårde) vises uden godkendelse. Her kan admin se de nyeste og skjule et.</summary>
public sealed class VinduerModel(ShowcaseService showcases) : AdminPageModel
{
    public IReadOnlyList<ShowcaseAdminRow> Items { get; private set; } = [];

    [BindProperty(SupportsGet = true, Name = "besked")]
    public string? Message { get; set; }

    public string? MessageText => Message switch
    {
        "skjult" => "Skjult.",
        "vist" => "Vises igen.",
        "vaek" => "Det findes ikke længere.",
        _ => null,
    };

    public async Task OnGetAsync(CancellationToken ct) => Items = await showcases.ListForAdminAsync(200, ct);

    public async Task<IActionResult> OnGetBilledeAsync(Guid id, CancellationToken ct) =>
        await showcases.GetPreviewForAdminAsync(id, ct) is { } p ? File(p.Bytes, p.ContentType) : NotFound();

    public async Task<IActionResult> OnPostHideAsync(Guid id, bool hidden, CancellationToken ct) =>
        Redirect("/admin/vinduer?besked=" + (await showcases.SetHiddenAsync(id, hidden, ct) ? hidden ? "skjult" : "vist" : "vaek"));
}
