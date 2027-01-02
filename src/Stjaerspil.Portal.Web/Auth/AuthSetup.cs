using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Stjaerspil.Portal.Application;
using Stjaerspil.Portal.Application.Login;

namespace Stjaerspil.Portal.Web.Auth;

public static class AuthSetup
{
    /// <summary>I HttpContext.Items: nummeret på et ægte login, der ikke gælder mere.</summary>
    public const string RejectedSession = "afvist-login";
    public const string LoginRateLimit = "login";
    public const string DeleteRateLimit = "slet";
    /// <summary>Spillede runder (/api/v1/rounds): højst så mange pr. IP pr. 10 minutter, kun i hukommelsen.</summary>
    public const string RoundRateLimit = "runder";
    public const int MaxRoundsPerIpPer10Minutes = 200;
    /// <summary>Besøg (/api/v1/visits): højst så mange pr. IP pr. 10 minutter. En hel skole kan sidde bag samme IP.</summary>
    public const string VisitRateLimit = "besoeg";
    public const int MaxVisitReportsPerIpPer10Minutes = 2000;
    /// <summary>Statistik fra appen (/api/v1/app): for sig, så en kø, der tømmes, ikke bruger af hjemmesidens.</summary>
    public const string AppStatsRateLimit = "app";

    public static IServiceCollection AddPortalAuth(this IServiceCollection services, IConfiguration configuration, IHostEnvironment env)
    {
        var portal = configuration.GetSection(PortalOptions.SectionName).Get<PortalOptions>() ?? new();
        var login = configuration.GetSection(LoginOptions.SectionName).Get<LoginOptions>() ?? new();

        services.AddHttpContextAccessor();
        services.AddScoped<PortalCookies>();
        services.AddScoped<CurrentUser>();

        services.AddAuthentication(PortalClaims.Scheme)
            .AddCookie(PortalClaims.Scheme, o =>
            {
                // Én cookie på .stjaerspillet.dk, så login gælder portalen og alle spil.
                o.Cookie.Name = "stj_login";
                o.Cookie.Domain = string.IsNullOrWhiteSpace(portal.CookieDomain) ? null : portal.CookieDomain;
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = env.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
                o.ExpireTimeSpan = login.SessionLifetime;
                o.SlidingExpiration = false;
                o.LoginPath = "/log-ind";
                o.AccessDeniedPath = "/";
                o.ReturnUrlParameter = "tilbage";
                o.Events.OnValidatePrincipal = ValidateSessionAsync;
            });
        services.AddAuthorization();

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(LoginRateLimit, ctx => RateLimitPartition.GetFixedWindowLimiter(
                IpKey.For(ctx.Connection.RemoteIpAddress) ?? "ukendt",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = login.MaxRequestsPerIpPer10Minutes, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
            // Sletning: kun POST tæller (at se bekræftelsessiden må ikke ramme loftet).
            o.AddPolicy(DeleteRateLimit, ctx => HttpMethods.IsPost(ctx.Request.Method)
                ? RateLimitPartition.GetFixedWindowLimiter(
                    "slet:" + (IpKey.For(ctx.Connection.RemoteIpAddress) ?? "ukendt"),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = login.MaxRequestsPerIpPer10Minutes, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 })
                : RateLimitPartition.GetNoLimiter("slet-get"));
            o.AddPolicy(RoundRateLimit, ctx => RateLimitPartition.GetFixedWindowLimiter(
                "runder:" + (IpKey.For(ctx.Connection.RemoteIpAddress) ?? "ukendt"),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = MaxRoundsPerIpPer10Minutes, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
            o.AddPolicy(VisitRateLimit, ctx => RateLimitPartition.GetFixedWindowLimiter(
                "besoeg:" + (IpKey.For(ctx.Connection.RemoteIpAddress) ?? "ukendt"),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = MaxVisitReportsPerIpPer10Minutes, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
            o.AddPolicy(AppStatsRateLimit, ctx => RateLimitPartition.GetFixedWindowLimiter(
                "app:" + (IpKey.For(ctx.Connection.RemoteIpAddress) ?? "ukendt"),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = MaxVisitReportsPerIpPer10Minutes, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
            o.OnRejected = async (ctx, ct) =>
            {
                ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                await ctx.HttpContext.Response.WriteAsync("For mange forsøg. Vent lidt og prøv igen.", ct);
            };
        });

        return services;
    }

    /// <summary>Hver forespørgsel: findes login-sessionen stadig, og er kontoen ikke spærret?</summary>
    private static async Task ValidateSessionAsync(CookieValidatePrincipalContext context)
    {
        var sessionId = context.Principal?.GetSessionId();
        var sessions = context.HttpContext.RequestServices.GetRequiredService<SessionService>();
        var active = sessionId is { } id ? await sessions.ValidateAsync(id, context.HttpContext.RequestAborted) : null;
        if (active is null || active.AccountId != context.Principal?.GetAccountId())
        {
            // Kun PlayerApi bruger det, til at se, om kontoen er slettet.
            if (sessionId is { } rejected) context.HttpContext.Items[RejectedSession] = rejected;
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(PortalClaims.Scheme);
            return;
        }

        if (active.IsAdmin != context.Principal.IsInRole(PortalClaims.AdminRole))
        {
            context.ReplacePrincipal(PortalClaims.Create(active.AccountId, active.SessionId, active.IsAdmin));
            context.ShouldRenew = true;
        }
    }
}
