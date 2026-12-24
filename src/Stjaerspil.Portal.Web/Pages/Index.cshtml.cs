using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Web.Auth;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages;

public sealed class IndexModel(CurrentUser user, FrontPageGames games, IWebHostEnvironment env) : PageModel
{
    public bool IsLoggedIn => user.IsLoggedIn;

    /// <summary>Spillene på kortet (fra konfigurationen).</summary>
    public IReadOnlyList<GameLink> Games { get; } = games.Get();

    /// <summary>Antal billedark til kortet (wwwroot/kort/ark-N-lille.webp, lavet af tools/kort).</summary>
    public int MapSheets { get; } = SheetCount.GetOrAdd(env.WebRootPath ?? "", static root =>
        Directory.Exists(Path.Combine(root, "kort")) ? Directory.GetFiles(Path.Combine(root, "kort"), "ark-*-lille.webp").Length : 0);

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> SheetCount = new();

    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true, Name = "besked")]
    public string? Message { get; set; }

    public bool AccountDeleted => Message == "konto-slettet" && !IsLoggedIn;
}
