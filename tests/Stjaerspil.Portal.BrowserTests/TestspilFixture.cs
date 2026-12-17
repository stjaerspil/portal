using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>
/// Portalen med testspillet (games/test) under /spil/test/ på samme vært, ligesom spillene på https://stjaerspillet.dk/spil/&lt;navn&gt;/.
/// I drift lægger Coolify (Traefik) spillet der; i testen serverer et test-filter spillets filer.
/// </summary>
public sealed class TestspilFixture : BrowserFixture
{
    /// <summary>Admin-nummer (lokalt, uden +45).</summary>
    public const string AdminPhone = "42999999";

    public string PortalUrl => BaseUrl;
    public string GameUrl => BaseUrl + "/spil/test/";

    protected override void ConfigurePortal(IWebHostBuilder builder)
    {
        builder.UseSetting("Login:AdminPhones:0", "+45" + AdminPhone);
        builder.ConfigureServices(s => s.AddSingleton<IStartupFilter>(new GameHost()));
    }

    private sealed class GameHost : IStartupFilter
    {
        private const string Prefix = "/spil/test/";
        private static readonly string GameDir = FindGameDir();

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (ctx, nextMiddleware) =>
            {
                var path = ctx.Request.Path.Value ?? "";
                if (!path.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    await nextMiddleware(ctx);
                    return;
                }
                var name = path[Prefix.Length..];
                if (name == "") name = "index.html";
                var file = Path.Combine(GameDir, name);
                if (name.Contains("..") || name.Contains('/') || !File.Exists(file))
                {
                    ctx.Response.StatusCode = 404;
                    return;
                }
                ctx.Response.ContentType = Path.GetExtension(file) switch
                {
                    ".js" => "text/javascript; charset=utf-8",
                    ".css" => "text/css; charset=utf-8",
                    _ => "text/html; charset=utf-8",
                };
                await ctx.Response.SendFileAsync(file);
            });
            next(app);
        };

        private static string FindGameDir()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "games", "test"))) dir = dir.Parent;
            return Path.Combine(dir?.FullName ?? throw new DirectoryNotFoundException("games/test"), "games", "test");
        }
    }
}
