using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Kontoens spillere: GET /api/v1/players, til appens egen "Hvem spiller?". Kræver login. Kun det, valget skal bruge:
/// aldrig fødselsår, mobilnummer eller indstillinger.
/// </summary>
public static class PlayerApi
{
    public static void MapPlayerApi(this RouteGroupBuilder api) => api.MapGet("/players", ListAsync);

    /// <summary>Appen sletter børnenes spil på enheden, når den får denne kode, og aldrig ved et andet svar.</summary>
    public const string AccountDeleted = "konto-slettet";

    private static async Task<IResult> ListAsync(HttpContext http, CurrentUser user, ProfileService profiles, SessionService sessions, CancellationToken ct)
    {
        if (user.AccountId is not { } accountId)
            return http.Items[AuthSetup.RejectedSession] is Guid session && await sessions.EndedByAccountDeletionAsync(session, ct)
                ? Results.Json(new { fejl = "Kontoen er slettet.", kode = AccountDeleted }, statusCode: StatusCodes.Status401Unauthorized)
                : ContentApi.Error(StatusCodes.Status401Unauthorized, "Log ind først.");
        var all = await profiles.GetProfilesAsync(accountId, ct);
        return Results.Ok(new { items = all.Select(p => new PlayerChoice(p.Id, p.FirstName, Avatars.Url(p.Avatar), p.IsOwner)) });
    }
}

/// <param name="Id">Profilens faste id, som i /mig. Sendes i headeren <see cref="StatedPlayer.Header"/>.</param>
/// <param name="Name">Fornavnet, også når det ikke må vises for andre: listen er kun til kontoen selv.</param>
/// <param name="Figur">Den tegnede figur, fx "/figur/fox-2-1-0-5.svg".</param>
/// <param name="IsAdult">Den voksne selv eller et barn.</param>
public sealed record PlayerChoice(Guid Id, string Name, string Figur, bool IsAdult);
