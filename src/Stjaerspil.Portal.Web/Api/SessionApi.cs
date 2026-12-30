using Microsoft.AspNetCore.Authentication;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Log ud på denne enhed: DELETE /api/v1/session, til appens "Log ud". Afslutter kun den session, kaldet kommer med.
/// Svaret er det samme, når sessionen allerede er væk, så appen roligt kan prøve igen.
/// </summary>
public static class SessionApi
{
    public static void MapSessionApi(this RouteGroupBuilder api) => api.MapDelete("/session", EndAsync);

    private static async Task<IResult> EndAsync(HttpContext http, SessionService sessions, PortalCookies cookies, CancellationToken ct)
    {
        if (http.User.GetSessionId() is { } sessionId)
            await sessions.RevokeAsync(sessionId, ct);
        await http.SignOutAsync(PortalClaims.Scheme);
        cookies.ClearActiveProfile(http.Response);
        return Results.NoContent();
    }
}
