using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Admin;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>Ét stykke indhold med data (JSON) pænt formateret, så admin kan se hvad spillet har gemt.</summary>
public sealed class IndholdModel(AdminService admin) : AdminPageModel
{
    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        // Vis æøå og tegn som de er; Razor HTML-koder dem i <pre>.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public QueueItem? Item { get; private set; }
    public string Json { get; private set; } = "";

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        if (await admin.GetContentAsync(id, ct) is not { } found) return NotFound();
        Item = found.Item;
        try
        {
            using var doc = JsonDocument.Parse(found.Data);
            Json = JsonSerializer.Serialize(doc.RootElement, Pretty);
        }
        catch (JsonException)
        {
            Json = found.Data;
        }
        return Page();
    }
}
