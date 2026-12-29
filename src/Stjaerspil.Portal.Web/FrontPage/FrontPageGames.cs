using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.FrontPage;

/// <summary>De spil fra konfigurationen, som forsiden må vise: kendt sted, navn og en adresse vi stoler på.</summary>
public sealed class FrontPageGames(IOptionsMonitor<FrontPageOptions> options, GameOrigins origins, ILogger<FrontPageGames> logger)
{
    /// <summary>Stederne på kortet. Skal passe med STEDER i wwwroot/js/verden.js.</summary>
    public static readonly IReadOnlyList<string> Places =
        ["skolen", "boernehaven", "hallen", "tavernaen", "soeen", "kirken", "brugsen", "bakkegaarden", "legepladsen", "gamleskole", "bondegaarden",
         "spejderhytten", "baalhytten", "engsoeen", "brandstationen", "borgen", "ridderlejren", "minen", "hullet", "vulkanen", "tivoli",
         "pariserhjulet", "cirkus", "scenen", "racerbanen", "stationen", "remisen", "fabrikken", "moellen", "haven", "gaasedammen", "havnen",
         "fyrtaarnet", "stranden", "oeen", "skibet", "pizzeriaet", "badeland", "flyvepladsen"];

    public const int MaxNameLength = 60;

    public IReadOnlyList<GameLink> Get()
    {
        var games = Select(options.CurrentValue.Games, origins.SafeReturnUrl, out var skipped);
        foreach (var game in skipped)
            logger.LogWarning("Spil på forsiden springes over (ukendt sted, tomt navn, forkert adresse eller stedet er brugt): {Place} {Url}", game.Place, game.Url);
        return games;
    }

    /// <summary>
    /// Højst ét spil pr. sted (det første vinder). <paramref name="safeUrl"/> giver den sikre adresse
    /// (lokal sti eller et af vores spil-subdomæner) eller null.
    /// </summary>
    public static IReadOnlyList<GameLink> Select(IEnumerable<GameLink>? configured, Func<string?, string?> safeUrl, out IReadOnlyList<GameLink> skipped)
    {
        var result = new List<GameLink>();
        var rejected = new List<GameLink>();
        foreach (var game in configured ?? [])
        {
            var place = (game.Place ?? "").Trim().ToLowerInvariant();
            var name = (game.Name ?? "").Trim();
            var url = safeUrl(game.Url?.Trim());
            if (!Places.Contains(place) || name.Length is 0 or > MaxNameLength || url is null || result.Any(g => g.Place == place))
            {
                rejected.Add(game);
                continue;
            }
            result.Add(new GameLink { Place = place, Name = name, Url = url, IdeaBy = game.IdeaBy });
        }
        skipped = rejected;
        return result;
    }
}
