using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages.MineStjerner;

/// <summary>Et spil på "Mine stjerner" med barnets bedste plads og stjerner.</summary>
public sealed record StarCard(string Url, string Title, string? Image, int? Rank, int? Stars);

/// <summary>"Mine stjerner": barnets stjerner lagt sammen og den bedste plads i hvert spil. Åbnes ved et tryk på figuren i menuen.</summary>
[Authorize]
public sealed class IndexModel(CurrentUser user, StarService stars, FrontPageGames games, IFileVersionProvider versions) : PageModel
{
    public Profile Player { get; private set; } = null!;
    public IReadOnlyList<StarCard> Cards { get; private set; } = [];
    public int Total => Cards.Sum(c => c.Stars ?? 0);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (await user.GetActiveProfileAsync(ct) is not { } player) return Redirect("/profil/vaelg");
        Response.Headers.CacheControl = "private, no-store";
        Player = player;
        var standings = (await stars.GetAsync(player.Id, ct)).ToDictionary(s => s.Game);
        // Kun spil på kortet, så barnet altid kan trykke på dem.
        Cards = [.. GameCatalog.ForOverview(games.Get())
            .Where(g => standings.ContainsKey(g.Id))
            .Select(g => (game: g, s: standings[g.Id]))
            .Where(x => x.s.Rank is not null || x.s.Stars > 0)
            .Select(x => new StarCard(x.game.Url, x.game.Title, Image(x.game), x.s.Rank, x.s.Stars))
            .OrderByDescending(c => c.Stars ?? 0).ThenBy(c => c.Rank ?? int.MaxValue)];
        return Page();
    }

    private string? Image(GameInfo game) =>
        GameShelf.IconFor(game.Url) is { } icon ? versions.AddFileVersionToPath(Request.PathBase, $"/img/forside/{icon}-320.webp") : game.Images.FirstOrDefault();
}
