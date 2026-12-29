using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Developer;

/// <summary>Spil under udvikling og deres plads på kortet. Sendes kun til browseren i developer mode.</summary>
public static class DeveloperGames
{
    /// <summary>Stederne skal passe med <c>place</c> i spillenes game.json i repoet games. Tag linjen ud, når spillet står i FrontPage:Games.</summary>
    public static readonly IReadOnlyList<GameLink> All =
    [
        new() { Place = "vulkanen", Name = "Bank på!", Url = "/spil/bank-paa/" },
        new() { Place = "tivoli", Name = "Stjær Tivoli", Url = "/spil/tivoli/" },
        new() { Place = "minen", Name = "Stjær Mine", Url = "/spil/mine/" },
        new() { Place = "moellen", Name = "Eventyret", Url = "/spil/eventyr/" },
        new() { Place = "engsoeen", Name = "Dyrefrisøren", Url = "/spil/dyrefrisoeren/" },
        new() { Place = "oeen", Name = "Dinokamp", Url = "/spil/dinokamp/" },
    ];

    /// <summary>Dem, der ikke allerede er på kortet. Et udgivet spil vinder både over samme spil og over samme sted.</summary>
    public static IReadOnlyList<GameLink> NotOnMap(IReadOnlyList<GameLink> published) =>
        [.. All.Where(g => !published.Any(p => p.Place == g.Place || GameCatalog.SameUrl(p.Url, g.Url)))];
}
