using Stjaerspil.Portal.Web.Auth;
using Stjaerspil.Portal.Web.Developer;
using Stjaerspil.Portal.Web.FrontPage;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Developer mode: /api/v1/developer. Bruges kun af forsiden (js/udvikler.js) og af /sdk/udvikler.js, som melder aktivitet.
/// Nøglen kommer altid i headeren <see cref="KeyHeader"/>, aldrig i en adresse, for adresser ender i logge. Er der ingen kode, svarer alt 404.
/// </summary>
public static class DeveloperApi
{
    public const string KeyHeader = "X-Stjaer-Udvikler";

    public static void MapDeveloperApi(this RouteGroupBuilder api)
    {
        var developer = api.MapGroup("/developer");
        developer.AddEndpointFilter(async (ctx, next) =>
            ctx.HttpContext.RequestServices.GetRequiredService<DeveloperMode>().IsEnabled
                ? await next(ctx)
                : ContentApi.Error(StatusCodes.Status404NotFound, "Findes ikke."));
        developer.MapPost("", Start);
        developer.MapGet("", Games);
        developer.MapPost("/activity", (HttpContext http, DeveloperMode mode) => mode.Touch(Key(http)) ? Results.NoContent() : Ended());
        developer.MapDelete("", (HttpContext http, DeveloperMode mode) =>
        {
            mode.End(Key(http));
            return Results.NoContent();
        });
    }

    private static IResult Start(HttpContext http, DeveloperCode body, DeveloperMode mode) =>
        mode.Start(IpKey.For(http.Connection.RemoteIpAddress) ?? "ukendt", body.Code, out var key) switch
        {
            DeveloperStart.Started => Results.Ok(new { key }),
            DeveloperStart.Paused => ContentApi.Error(StatusCodes.Status429TooManyRequests, "For mange forsøg. Vent et kvarter."),
            _ => ContentApi.Error(StatusCodes.Status403Forbidden, "Forkert kode."),
        };

    /// <summary>At åbne kortet er også aktivitet.</summary>
    private static IResult Games(HttpContext http, DeveloperMode mode, FrontPageGames published) =>
        mode.Touch(Key(http))
            ? Results.Ok(new { games = DeveloperGames.NotOnMap(published.Get()).Select(g => new { place = g.Place, name = g.Name, url = g.Url }) })
            : Ended();

    private static string? Key(HttpContext http) => http.Request.Headers[KeyHeader].ToString();

    private static IResult Ended() => ContentApi.Error(StatusCodes.Status401Unauthorized, "Developer mode er slut.");
}

public sealed record DeveloperCode(string? Code);
