using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Pages;

/// <summary>Forslag til en ny forside med store billeder i stedet for bykortet. Bykortet er stadig forsiden.</summary>
public sealed class ForsideV3Model(FrontPageGames games, IFileVersionProvider versions) : PageModel
{
    public IReadOnlyList<GameRow> Rows { get; } = GameShelf.Rows(games.Get());

    /// <summary>Den slags, der er valgt, fx ?slags=dyr. Tom eller ukendt: hele forsiden.</summary>
    [BindProperty(SupportsGet = true, Name = "slags")]
    public string? Kind { get; set; }

    public GameRow? Chosen => Rows.FirstOrDefault(r => r.Kind.Id == Kind);

    /// <summary>Hvor mange felter siden deles i, når en slags er valgt: få spil får store billeder.</summary>
    public static int Grid(GameRow row) => row.Slots switch { <= 3 => 3, <= 6 => 6, _ => 15 };

    public string Image(string icon, int width) => versions.AddFileVersionToPath(Request.PathBase, $"/img/forside/{icon}-{width}.webp");
}
