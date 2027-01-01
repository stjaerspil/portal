using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Developer;

/// <summary>
/// Spil under udvikling og deres plads på kortet. Sendes kun til browseren i developer mode, både til kortet og til "Undervejs" på "Alle spil".
/// Tekst og billeder står i <see cref="GameCatalog.Upcoming"/>.
/// </summary>
public static class DeveloperGames
{
    /// <summary>Stederne skal passe med <c>place</c> i spillenes game.json i repoet games. Tag linjen ud, når spillet står i FrontPage:Games.</summary>
    public static readonly IReadOnlyList<GameLink> All =
    [
        new() { Place = "vulkanen", Name = "Stak op!", Url = "/spil/stak-op/" },
        new() { Place = "cirkus", Name = "Tryllekridtet", Url = "/spil/tryllekridtet/" },
        new() { Place = "pariserhjulet", Name = "Stjær Flipper", Url = "/spil/flipper/" },
        new() { Place = "fyrtaarnet", Name = "Dyrehospitalet", Url = "/spil/dyrehospitalet/" },
        new() { Place = "flyvepladsen", Name = "Forskermuseet", Url = "/spil/forskermuseet/" },
        new() { Place = "skibet", Name = "Monster", Url = "/spil/monster/" },
        new() { Place = "havnen", Name = "Skyriget", Url = "/spil/skyriget/" },
    ];

    /// <summary>Dem, der ikke allerede er på kortet. Et udgivet spil vinder både over samme spil og over samme sted.</summary>
    public static IReadOnlyList<GameLink> NotOnMap(IReadOnlyList<GameLink> published) =>
        [.. All.Where(g => !published.Any(p => p.Place == g.Place || GameCatalog.SameUrl(p.Url, g.Url)))];
}
