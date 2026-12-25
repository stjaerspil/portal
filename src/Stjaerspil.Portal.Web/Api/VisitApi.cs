using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Besøg i spillene: POST /api/v1/visits. SDK'et kalder selv, når et spil åbnes, og mens det er fremme, også uden login
/// (statistik i admin). Kontoen og profilen gemmes ikke, kun om der var logget ind. Begrænset pr. IP i hukommelsen
/// (IP-adressen gemmes ikke).
/// </summary>
public static class VisitApi
{
    public static void MapVisitApi(this RouteGroupBuilder api)
    {
        api.MapPost("/visits", ReportAsync).RequireRateLimiting(AuthSetup.VisitRateLimit);
    }

    private static async Task<IResult> ReportAsync(HttpContext http, VisitBody body, CurrentUser user, VisitService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        return body.Visit is { } visit && await service.ReportAsync(game, visit, body.Device, body.Seconds ?? 0, user.IsLoggedIn, ct)
            ? Results.NoContent()
            : ContentApi.Error(StatusCodes.Status400BadRequest, "visit og device skal være id'er, og seconds et helt tal fra 0 til 43200.");
    }
}

/// <param name="Visit">Et tilfældigt id for besøget, nyt hver gang spillet åbnes.</param>
/// <param name="Device">Et tilfældigt id, SDK'et laver på enheden.</param>
/// <param name="Seconds">Hvor længe spillet har været fremme på skærmen indtil nu.</param>
public sealed record VisitBody(Guid? Visit, Guid? Device, int? Seconds);
