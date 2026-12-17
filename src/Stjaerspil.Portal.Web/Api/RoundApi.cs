using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Spillede runder: POST /api/v1/rounds. Hvert spil kan sende hver færdig runde, også uden login, så vi kan se, hvor
/// meget spillene bruges, og hvor svære banerne er (statistik i admin). Kun tal; med login gemmes profilen også.
/// Begrænset pr. IP i hukommelsen (IP-adressen gemmes ikke).
/// </summary>
public static class RoundApi
{
    public static void MapRoundApi(this RouteGroupBuilder api)
    {
        api.MapPost("/rounds", SubmitAsync).RequireRateLimiting(AuthSetup.RoundRateLimit);
    }

    private static async Task<IResult> SubmitAsync(HttpContext http, RoundBody body, CurrentUser user, RoundService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (body.Points is not { } points) return ContentApi.Error(StatusCodes.Status400BadRequest, "points mangler.");
        var status = await service.SubmitAsync(game, new RoundInput(body.Level ?? 0, points, body.Trophy, body.Device),
            await ContentApi.ViewerAsync(user, ct), ct);
        return status switch
        {
            RoundStatus.Saved => Results.NoContent(),
            RoundStatus.TooSoon => ContentApi.Error(StatusCodes.Status429TooManyRequests, "Vent lidt før næste runde sendes."),
            _ => ContentApi.Error(StatusCodes.Status400BadRequest,
                "points skal være et helt tal fra 0, level fra 0, trophy små bogstaver og device et id."),
        };
    }
}

/// <param name="Level">Banen (udeladt: 0).</param>
/// <param name="Points">Rundens point.</param>
/// <param name="Trophy">Pokalen, runden gav (fx "bronze"), eller udeladt.</param>
/// <param name="Device">Et tilfældigt id, SDK'et laver på enheden.</param>
public sealed record RoundBody(int? Level, long? Points, string? Trophy, Guid? Device);
