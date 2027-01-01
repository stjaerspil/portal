using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Domain.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Barnets stjerner. POST /api/v1/stars: spillet sender summen, og portalen husker den højeste. GET /api/v1/stars: barnets egne stjerner og
/// bedste plads i alle spil, til appens "Mine stjerner". Begge kræver login.
/// </summary>
public static class StarApi
{
    public static void MapStarApi(this RouteGroupBuilder api)
    {
        api.MapGet("/stars", ListAsync);
        api.MapPost("/stars", SubmitAsync);
    }

    /// <summary>Kræver ikke X-Stjaer-Spil, for listen hører ikke til ét spil. Også spil, der ikke er på hjemmesidens kort: appens kort er et andet.</summary>
    private static async Task<IResult> ListAsync(CurrentUser user, StarService service, CancellationToken ct)
    {
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        var all = await service.GetAsync(viewer.ProfileId, ct);
        return Results.Ok(new { items = all.Where(s => s.Rank is not null || s.Stars > 0).OrderBy(s => s.Game, StringComparer.Ordinal) });
    }

    private static async Task<IResult> SubmitAsync(HttpContext http, StarInput input, CurrentUser user, StarService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        if (input.Stars is not { } stars) return ContentApi.Error(StatusCodes.Status400BadRequest, "stars mangler.");
        var (status, total) = await service.SubmitAsync(game, viewer, stars, ct);
        return status switch
        {
            StarStatus.Saved => Results.Ok(new { stars = total }),
            StarStatus.Gone => ContentApi.NotLoggedIn(),
            _ => ContentApi.Error(StatusCodes.Status400BadRequest, $"stars skal være et helt tal fra 0 til {StarCount.MaxStars}."),
        };
    }
}

/// <param name="Stars">Alle barnets stjerner i spillet lagt sammen.</param>
public sealed record StarInput(int? Stars);
