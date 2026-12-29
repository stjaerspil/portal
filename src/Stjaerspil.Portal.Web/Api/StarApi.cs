using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Domain.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>Barnets stjerner i det kaldende spil: POST /api/v1/stars. Spillet sender summen, og portalen husker den højeste. Kræver login.</summary>
public static class StarApi
{
    public static void MapStarApi(this RouteGroupBuilder api) => api.MapPost("/stars", SubmitAsync);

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
