using System.Collections.Concurrent;
using Markdig;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages.AlleSpil;

/// <summary>
/// Siden om ét spil (/alle-spil/{navn}, hvor navn er <see cref="GameInfo.Slug"/>): overskrift, første billede, formålet og alt, hvad spillet kan, til forældrene.
/// Teksten står i Content/spil/{id}.md (Markdown med tabeller, uden HTML). Musikken står i <see cref="GameCatalog.Music"/>.
/// </summary>
public sealed class SpilModel(FrontPageGames games) : PageModel
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().DisableHtml().Build();
    private static readonly ConcurrentDictionary<string, string?> Rendered = new();

    public GameInfo Game { get; private set; } = null!;
    public string Html { get; private set; } = "";
    public IReadOnlyList<MusicTrack> Music { get; private set; } = [];

    public IActionResult OnGet(string? navn)
    {
        // Kun spil, der er på kortet, og som har en side.
        var game = GameCatalog.ForOverview(games.Get()).FirstOrDefault(g => g.Slug == navn?.Trim('/').ToLowerInvariant());
        var html = game is null ? null : Render(game.Id);
        if (game is null || html is null) return NotFound();
        Game = game;
        Html = html;
        Music = GameCatalog.Music.GetValueOrDefault(game.Id) ?? [];
        return Page();
    }

    /// <summary>Har spillet en side? (Bruges af oversigten til "Læs mere".)</summary>
    public static bool HasPage(GameInfo game) => Render(game.Id) is not null;

    private static string? Render(string id) => Rendered.GetOrAdd(id, s =>
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(s, "^[a-z0-9-]{1,40}$")) return null;
        using var stream = typeof(SpilModel).Assembly.GetManifestResourceStream($"Stjaerspil.Portal.Web.Content.spil.{s}.md");
        if (stream is null) return null;
        using var reader = new StreamReader(stream);
        return Markdown.ToHtml(reader.ReadToEnd(), Pipeline);
    });
}
