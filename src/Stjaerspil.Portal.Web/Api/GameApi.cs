using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// API'et som spillene kalder gennem /sdk/stjaer.js. Spillene ligger på portalens eget domæne under /spil/&lt;navn&gt;/,
/// så kaldene er same-origin og login-cookien følger med. Der er ingen CORS: andre sider kan ikke læse svarene.
/// Spillene får aldrig mobilnummeret, og kun navnet hvis det må vises.
/// </summary>
public static class GameApi
{
    public static IServiceCollection AddGameApi(this IServiceCollection services)
    {
        services.AddSingleton<GameOrigins>();
        return services;
    }

    public static IEndpointRouteBuilder MapGameApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1");
        api.AddEndpointFilter(async (ctx, next) =>
        {
            var http = ctx.HttpContext;
            // Svar afhænger af hvem der er logget ind: må aldrig caches.
            http.Response.Headers.CacheControl = "no-store";

            // Ændringer kræver portalens egen Origin og JSON, så en formular eller "simpel" request fra et andet sted ikke virker.
            if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method))
            {
                var origin = http.Request.Headers.Origin.ToString();
                var self = $"{http.Request.Scheme}://{http.Request.Host}";
                // Med en krop skal det være JSON (en formular eller text/plain fra en anden side bliver afvist).
                var hasBody = http.Request.ContentLength > 0 || http.Request.ContentType is not null
                              || http.Request.Headers.TransferEncoding.Count > 0;
                var json = !hasBody || http.Request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) == true;
                if (origin != self || !json)
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
            }
            return await next(ctx);
        });

        // Alt, der hører til en spiller, kan få at vide, hvem det gælder (X-Stjaer-Spiller).
        var game = api.MapGroup("");
        game.AddEndpointFilter(StatedPlayer.FilterAsync);
        game.MapGet("/mig", GetMeAsync);
        game.MapContentApi();
        game.MapSavedStateApi();
        game.MapShowcaseApi();
        game.MapScoreApi();
        game.MapStarApi();
        game.MapRoundApi();
        game.MapVisitApi();

        // Uden for: listen skal kunne hentes, også når den spiller, appen husker, er slettet.
        api.MapPlayerApi();
        // Uden for: man skal kunne logge ud, også uden en spiller.
        api.MapSessionApi();
        // Uden for: statistikken fra appen hører aldrig til en spiller.
        api.MapAppStatsApi();
        api.MapDeveloperApi();
        return app;
    }

    internal static async Task<MeResponse> GetMeAsync(HttpContext http, CurrentUser user, CancellationToken ct)
    {
        var portal = $"{http.Request.Scheme}://{http.Request.Host}";
        var links = new PortalLinks(portal, $"{portal}/log-ind", $"{portal}/profil/vaelg");
        if (!user.IsLoggedIn) return new MeResponse(false, null, [], links);

        var profile = await user.GetActiveProfileAsync(ct);
        if (profile is null) return new MeResponse(true, null, [], links);

        var avatar = Avatars.Get(profile.Avatar);
        var player = new Player(profile.Id, avatar.Key, avatar.Emoji, avatar.Name,
            profile.NameMayBeShown ? profile.FirstName : null, profile.IsOwner, Avatars.Url(profile.Avatar), profile.ShowcaseVisible);
        // Roller gælder kun når den voksne selv spiller, så et barn på forælderens enhed ikke får admin i spillet.
        string[] roles = profile.IsOwner && user.IsAdmin ? [PortalClaims.AdminRole] : [];
        return new MeResponse(true, player, roles, links);
    }
}

/// <summary>Svar fra GET /api/v1/mig.</summary>
/// <param name="LoggedIn">Er der en voksen logget ind på denne enhed?</param>
/// <param name="Player">Den profil der spiller lige nu. Null hvis ikke logget ind eller ingen profil endnu.</param>
/// <param name="Roles">Fx ["admin"]. Kun når den voksne selv spiller.</param>
/// <param name="Links">Portal-adresser. Tilføj ?tilbage=&lt;spillets adresse&gt; for at komme tilbage til spillet.</param>
public sealed record MeResponse(bool LoggedIn, Player? Player, string[] Roles, PortalLinks Links);

/// <param name="Id">Profilens faste id. Brug det til at gemme spillerens ting.</param>
/// <param name="Avatar">Figurens dyr, fx "fox" (som før figurbyggeren).</param>
/// <param name="Name">Fornavn, kun hvis det må vises for andre. Ellers null: vis figuren.</param>
/// <param name="IsAdult">Den voksne selv (kontoens egen profil) eller et barn.</param>
/// <param name="Figur">Den tegnede figur, fx "/figur/fox-2-1-0-5.svg" (samme oprindelse som spillene). Vis den i stedet for emoji.</param>
/// <param name="ShowcaseVisible">Må andre se det, spilleren bygger? Falsk: spillet skal ikke sende et vindue.</param>
public sealed record Player(Guid Id, string Avatar, string AvatarEmoji, string AvatarName, string? Name, bool IsAdult, string Figur, bool ShowcaseVisible);

public sealed record PortalLinks(string Portal, string Login, string ChoosePlayer);
