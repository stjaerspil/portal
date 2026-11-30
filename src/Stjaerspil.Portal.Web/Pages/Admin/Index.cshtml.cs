using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Admin;
using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>Godkendelseskøen (ældste først) og det senest godkendte, som kan skjules igen.</summary>
public sealed class IndexModel(AdminService admin) : AdminPageModel
{
    public IReadOnlyList<QueueItem> Pending { get; private set; } = [];
    public IReadOnlyList<QueueItem> Approved { get; private set; } = [];
    public int PendingTotal { get; private set; }

    [BindProperty(SupportsGet = true, Name = "besked")]
    public string? Message { get; set; }

    public string? MessageText => Message switch
    {
        "godkendt" => "Godkendt.",
        "afvist" => "Afvist.",
        "skjult" => "Skjult.",
        "aendret" => "Det er blevet ændret i mellemtiden. Se det igen.",
        "vaek" => "Det findes ikke længere.",
        _ => null,
    };

    public async Task OnGetAsync(CancellationToken ct)
    {
        Pending = await admin.ListContentAsync(ContentStatus.Pending, 50, ct);
        PendingTotal = await admin.CountPendingAsync(ct);
        Approved = await admin.ListContentAsync(ContentStatus.Approved, 20, ct);
    }

    public async Task<IActionResult> OnGetBilledeAsync(Guid id, CancellationToken ct) =>
        await admin.GetPreviewAsync(id, ct) is { } p ? File(p.Bytes, p.ContentType) : NotFound();

    public async Task<IActionResult> OnPostReviewAsync(Guid id, long version, string action, string? note, string? name, CancellationToken ct)
    {
        ReviewAction? review = action switch
        {
            "godkend" => ReviewAction.Approve,
            "afvis" => ReviewAction.Reject,
            "skjul" => ReviewAction.Hide,
            _ => null,
        };
        if (review is null) return BadRequest();
        var result = await admin.ReviewAsync(id, version, review.Value, note, ct, name);
        return Redirect("/admin?besked=" + result switch
        {
            ReviewResult.Done => Done(review.Value),
            ReviewResult.Gone => "vaek",
            _ => "aendret",
        });
    }

    private static string Done(ReviewAction action) => action switch
    {
        ReviewAction.Approve => "godkendt",
        ReviewAction.Reject => "afvist",
        _ => "skjult",
    };
    public static string Who(QueueItem item) =>
        item.CreatorName is null ? "(slettet spiller)"
            : $"{item.CreatorName}{(item.CreatorIsAdult == true ? " (voksen)" : "")}{(item.CreatorNameShown ? ", navnet vises for andre" : "")}";
}
