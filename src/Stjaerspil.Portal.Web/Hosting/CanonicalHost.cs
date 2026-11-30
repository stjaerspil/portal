using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application;

namespace Stjaerspil.Portal.Web.Hosting;

/// <summary>
/// Sender fx www.stjaerspillet.dk og stjaerspil.dk videre til stjaerspillet.dk med sti og forespørgsel bevaret.
/// Kun værter i listen omdirigeres, så spil på *.stjaerspillet.dk aldrig rammes.
/// </summary>
public static class CanonicalHost
{
    public static string? GetRedirectUrl(PortalOptions options, string requestHost, string pathAndQuery)
    {
        if (string.IsNullOrWhiteSpace(options.CanonicalHost) || string.IsNullOrWhiteSpace(requestHost))
            return null;

        var host = requestHost.Split(':')[0].TrimEnd('.');
        if (string.Equals(host, options.CanonicalHost, StringComparison.OrdinalIgnoreCase))
            return null;

        return options.RedirectHosts.Any(h => string.Equals(h, host, StringComparison.OrdinalIgnoreCase))
            ? $"https://{options.CanonicalHost}{pathAndQuery}"
            : null;
    }

    public static IApplicationBuilder UseCanonicalHost(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var options = context.RequestServices.GetRequiredService<IOptions<PortalOptions>>().Value;
            var url = GetRedirectUrl(options, context.Request.Host.Value ?? "",
                $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}");
            if (url is null)
            {
                await next(context);
                return;
            }
            context.Response.Redirect(url, permanent: true);
        });
}
