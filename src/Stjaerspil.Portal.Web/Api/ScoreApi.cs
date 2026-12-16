using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Ranglister: /api/v1/rangliste. Hver profils bedste point i det kaldende spil. Alle kan læse listen (top 100 og ens
/// egen plads); at sende en runde kræver login. Kun tal og figurer, ingen fri tekst, så ingen godkendelse.
/// </summary>
public static class ScoreApi
{
    public static void MapScoreApi(this RouteGroupBuilder api)
    {
        var scores = api.MapGroup("/rangliste");
        scores.MapGet("", GetAsync);
        scores.MapPost("", SubmitAsync);
    }

    private static async Task<IResult> GetAsync(HttpContext http, CurrentUser user, ScoreService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        var board = await service.GetAsync(game, await ContentApi.ViewerAsync(user, ct), ct);
        return Results.Ok(new
        {
            items = board.Top.Select(ScoreDto.From),
            mine = board.Mine is null ? null : ScoreDto.From(board.Mine),
        });
    }

    private static async Task<IResult> SubmitAsync(HttpContext http, ScoreInput input, CurrentUser user, ScoreService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (await ContentApi.ViewerAsync(user, ct) is not { } viewer) return ContentApi.NotLoggedIn();
        if (input.Points is not { } points) return ContentApi.Error(StatusCodes.Status400BadRequest, "points mangler.");
        var result = await service.SubmitAsync(game, viewer, points, ct);
        return result.Status switch
        {
            ScoreStatus.Saved => Results.Ok(new ScoreSubmitDto(result.Best, result.NewBest, result.Rank)),
            ScoreStatus.Gone => ContentApi.NotLoggedIn(),
            _ => ContentApi.Error(StatusCodes.Status400BadRequest,
                $"points skal være et helt tal fra 0 til {Domain.Play.Score.MaxPoints}."),
        };
    }
}

/// <param name="Points">Rundens point (et helt tal).</param>
public sealed record ScoreInput(long? Points);

/// <param name="Best">Spillerens bedste point i spillet (efter denne runde).</param>
/// <param name="NewBest">Slog runden den hidtil bedste (eller var det den første)?</param>
/// <param name="Rank">Spillerens plads på listen nu.</param>
public sealed record ScoreSubmitDto(long Best, bool NewBest, int Rank);

/// <summary>En plads på listen. Ingen profil-id: kun figur og (godkendt) navn.</summary>
public sealed record ScoreDto(int Rank, bool Mine, CreatorDto Creator, long Points, DateTimeOffset AchievedAt)
{
    public static ScoreDto From(ScoreView v) => new(v.Rank, v.Mine, CreatorDto.From(v.Creator), v.Points, v.AchievedAt);
}
