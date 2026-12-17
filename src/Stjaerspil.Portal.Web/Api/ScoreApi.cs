using Stjaerspil.Portal.Application.Play;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Ranglister: /api/v1/leaderboard (før /api/v1/rangliste, som stadig virker). Hver profils bedste point i det kaldende spil, pr. bane (`level`, 0 = hele spillet). Alle kan læse listen (top 100 og ens
/// egen plads); at sende en runde kræver login. Kun tal og figurer, ingen fri tekst, så ingen godkendelse.
/// </summary>
public static class ScoreApi
{
    public static void MapScoreApi(this RouteGroupBuilder api)
    {
        // "/leaderboard" er navnet fremover (engelske, generiske endpoints); "/rangliste" bliver for ældre spil.
        foreach (var path in new[] { "/leaderboard", "/rangliste" })
        {
            var scores = api.MapGroup(path);
            scores.MapGet("", GetAsync);
            scores.MapPost("", SubmitAsync);
        }
    }

    private static async Task<IResult> GetAsync(HttpContext http, int? level, CurrentUser user, ScoreService service, CancellationToken ct)
    {
        if (ContentApi.Game(http) is not { } game) return ContentApi.NoGame();
        if (!Domain.Play.GameRound.IsValidLevel(level ?? 0)) return ContentApi.Error(StatusCodes.Status400BadRequest, "level er ugyldig.");
        var board = await service.GetAsync(game, await ContentApi.ViewerAsync(user, ct), ct, level ?? 0);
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
        var result = await service.SubmitAsync(game, viewer, points, ct, input.Level ?? 0);
        return result.Status switch
        {
            ScoreStatus.Saved => Results.Ok(new ScoreSubmitDto(result.Best, result.NewBest, result.Rank)),
            ScoreStatus.Gone => ContentApi.NotLoggedIn(),
            _ => ContentApi.Error(StatusCodes.Status400BadRequest,
                $"points skal være et helt tal fra 0 til {Domain.Play.Score.MaxPoints}, og level fra 0 til {Domain.Play.GameRound.MaxLevel}."),
        };
    }
}

/// <param name="Points">Rundens point (et helt tal).</param>
/// <param name="Level">Banen (udeladt: 0, hele spillet).</param>
public sealed record ScoreInput(long? Points, int? Level = null);

/// <param name="Best">Spillerens bedste point i spillet (efter denne runde).</param>
/// <param name="NewBest">Slog runden den hidtil bedste (eller var det den første)?</param>
/// <param name="Rank">Spillerens plads på listen nu.</param>
public sealed record ScoreSubmitDto(long Best, bool NewBest, int Rank);

/// <summary>En plads på listen. Ingen profil-id: kun figur og (godkendt) navn.</summary>
public sealed record ScoreDto(int Rank, bool Mine, CreatorDto Creator, long Points, DateTimeOffset AchievedAt)
{
    public static ScoreDto From(ScoreView v) => new(v.Rank, v.Mine, CreatorDto.From(v.Creator), v.Points, v.AchievedAt);
}
