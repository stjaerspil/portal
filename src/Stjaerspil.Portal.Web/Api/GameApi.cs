using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Api;

/// <summary>
/// API'et som spillene kalder gennem /sdk/stjaer.js. Spillene ligger på portalens eget domæne under /spil/&lt;navn&gt;/,
/// så kaldene er same-origin og login-cookien følger med. CORS er der kun for de gamle subdomæner (*.stjaerspillet.dk).
/// Spillene får aldrig mobilnummeret, og kun navnet hvis det må vises.
/// </summary>
public static class GameApi
{
    public const string CorsPolicy = "games";

    public static IServiceCollection AddGameApi(this IServiceCollection services)
    {
        services.AddSingleton<GameOrigins>();
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<GameOrigins>((o, games) => o.AddPolicy(CorsPolicy, p => p
            .SetIsOriginAllowed(games.IsAllowedOrigin)
            .AllowCredentials()
            .WithMethods("GET", "POST", "PUT", "DELETE")
            .WithHeaders("Content-Type", "Accept")
            .SetPreflightMaxAge(TimeSpan.FromHours(1))));
        return services;
    }

    public static IEndpointRouteBuilder MapGameApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1").RequireCors(CorsPolicy);
        api.AddEndpointFilter(async (ctx, next) =>
        {
            var http = ctx.HttpContext;
            // Svar afhænger af hvem der er logget ind: må aldrig caches.
            http.Response.Headers.CacheControl = "no-store";

            // CORS bestemmer kun hvem der må LÆSE svaret. Ændringer kræver derfor selv en kendt Origin
            // (portalen eller et spil) og JSON, så en formular eller "simpel" request fra et andet sted ikke virker.
            if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method))
            {
                var origin = http.Request.Headers.Origin.ToString();
                var games = http.RequestServices.GetRequiredService<GameOrigins>();
                var self = $"{http.Request.Scheme}://{http.Request.Host}";
                // Med en krop skal det være JSON (en formular eller text/plain fra en anden side bliver afvist).
                var hasBody = http.Request.ContentLength > 0 || http.Request.ContentType is not null
                              || http.Request.Headers.TransferEncoding.Count > 0;
                var json = !hasBody || http.Request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) == true;
                if (!(origin == self || games.IsAllowedOrigin(origin)) || !json)
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
            }
            return await next(ctx);
        });

        api.MapGet("/mig", GetMeAsync);
        api.MapContentApi();
        api.MapSavedStateApi();
        api.MapShowcaseApi();
        api.MapScoreApi();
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
            profile.NameMayBeShown ? profile.FirstName : null, profile.IsOwner);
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
/// <param name="Avatar">Figurens nøgle, fx "fox".</param>
/// <param name="Name">Fornavn, kun hvis det må vises for andre. Ellers null: vis figuren.</param>
/// <param name="IsAdult">Den voksne selv (kontoens egen profil) eller et barn.</param>
public sealed record Player(Guid Id, string Avatar, string AvatarEmoji, string AvatarName, string? Name, bool IsAdult);

public sealed record PortalLinks(string Portal, string Login, string ChoosePlayer);
