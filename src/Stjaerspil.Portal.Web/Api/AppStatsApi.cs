using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Domain.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Statistik fra appen til iPad og iPhone: POST /api/v1/app/visits og /api/v1/app/rounds. De har deres egne adresser, så en ældre portal
/// svarer 404 i stedet for at tælle dem som hjemmesiden. Kaldene er uden login, og er der et, læses det ikke: konto, spiller og enhed gemmes
/// aldrig. Hvert besøg og hver runde har sit eget tilfældige nummer, så det, der sendes igen, kun tæller én gang, og intet binder to sammen.
/// </summary>
public static class AppStatsApi
{
    public static void MapAppStatsApi(this RouteGroupBuilder api)
    {
        api.MapPost("/app/visits", VisitAsync).RequireRateLimiting(AuthSetup.AppStatsRateLimit);
        api.MapPost("/app/rounds", RoundAsync).RequireRateLimiting(AuthSetup.AppStatsRateLimit);
    }

    private static async Task<IResult> VisitAsync(HttpContext http, AppVisitBody body, VisitService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        return body is { Visit: { } visit, Platform: { } platform, Seconds: { } seconds, Age: { } age }
            && await service.ReportAppAsync(game, visit, platform, seconds, age, ct)
            ? Results.NoContent()
            : ContentApi.Error(StatusCodes.Status400BadRequest,
                "visit skal være et id, platform ipad eller iphone, seconds fra 0 til 43200 og age fra 0 til 2592000.");
    }

    private static async Task<IResult> RoundAsync(HttpContext http, AppRoundBody body, RoundService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        return body is { Round: { } round, Platform: { } platform, Points: { } points, Age: { } age }
            && await service.SubmitAppAsync(game, round, platform, new RoundInput(body.Level ?? 0, points, body.Trophy, null), age, ct)
            ? Results.NoContent()
            : ContentApi.Error(StatusCodes.Status400BadRequest,
                "round skal være et id, platform ipad eller iphone, points et helt tal fra 0, level fra 0, trophy små bogstaver og age fra 0 til 2592000.");
    }
}

/// <param name="Visit">Et tilfældigt id, nyt hver gang et spil åbnes.</param>
/// <param name="Platform">"ipad" eller "iphone".</param>
/// <param name="Seconds">Hvor længe spillet har været fremme på skærmen indtil nu.</param>
/// <param name="Age">Hvor mange sekunder siden besøget begyndte. Ikke et klokkeslæt: enhedens ur kan gå forkert.</param>
public sealed record AppVisitBody(Guid? Visit, string? Platform, int? Seconds, int? Age);

/// <param name="Round">Et tilfældigt id for runden.</param>
/// <param name="Age">Hvor mange sekunder siden runden sluttede.</param>
public sealed record AppRoundBody(Guid? Round, string? Platform, int? Level, long? Points, string? Trophy, int? Age);
