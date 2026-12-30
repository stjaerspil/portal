using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// Headeren X-Stjaer-Spiller: kaldet siger selv, hvilken spiller det gælder (et profil-id). Så kan søskendes ting ikke
/// blandes sammen, når der skiftes spiller, mens et kald er på vej. Uden headeren gælder den valgte spiller (cookien stj_profil).
/// En forkert spiller afvises altid. Der falder aldrig tilbage til en anden, og svaret er det samme for en slettet og en fremmed.
/// </summary>
public static class StatedPlayer
{
    public const string Header = "X-Stjaer-Spiller";

    public static async ValueTask<object?> FilterAsync(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        var http = ctx.HttpContext;
        if (!http.Request.Headers.TryGetValue(Header, out var value)) return await next(ctx);
        if (!Guid.TryParseExact(value.ToString(), "D", out var id))
            return ContentApi.Error(StatusCodes.Status400BadRequest, $"{Header} skal være spillerens id.");

        // Uden login er der ingen spiller at tjekke. Hvert endpoint svarer, som det plejer (401 eller det offentlige).
        var user = http.RequestServices.GetRequiredService<CurrentUser>();
        if (user.IsLoggedIn && !await user.UseStatedPlayerAsync(id, http.RequestAborted))
            return Results.Json(new { fejl = "Spilleren findes ikke på kontoen.", kode = "ukendt-spiller" },
                statusCode: StatusCodes.Status403Forbidden);
        return await next(ctx);
    }
}
