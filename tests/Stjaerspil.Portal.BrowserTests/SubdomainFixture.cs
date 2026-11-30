using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Stjaerspil.Portal.BrowserTests;

/// <summary>
/// Portalen på portal.stjaerspil.test og testspillet (games/test) på spil.stjaerspil.test: samme "site",
/// ligesom stjaerspillet.dk og test.stjaerspillet.dk. Chromium sender begge navne til samme Kestrel,
/// og et test-filter serverer spillets filer, når værtsnavnet er spil.*.
/// </summary>
public sealed class SubdomainFixture : BrowserFixture
{
    public const string Domain = "stjaerspil.test";

    /// <summary>Admin-nummer (lokalt, uden +45).</summary>
    public const string AdminPhone = "42999999";

    public string PortalUrl => $"http://portal.{Domain}:{Port}";
    public string GameUrl => $"http://spil.{Domain}:{Port}";

    protected override void ConfigurePortal(IWebHostBuilder builder)
    {
        builder.UseSetting("Portal:CookieDomain", "." + Domain);
        builder.UseSetting("Portal:GameDomain", Domain);
        builder.UseSetting("Portal:AllowInsecureGameOrigins", "true");
        builder.UseSetting("Login:AdminPhones:0", "+45" + AdminPhone);
        builder.ConfigureServices(s => s.AddSingleton<IStartupFilter>(new GameHost()));
    }

    protected override string[] BrowserArgs =>
        [$"--host-resolver-rules=MAP *.{Domain} 127.0.0.1", "--no-proxy-server"];

    private sealed class GameHost : IStartupFilter
    {
        private static readonly string GameDir = FindGameDir();

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (ctx, nextMiddleware) =>
            {
                if (!ctx.Request.Host.Host.StartsWith("spil.", StringComparison.Ordinal))
                {
                    await nextMiddleware(ctx);
                    return;
                }
                var name = ctx.Request.Path.Value!.TrimStart('/');
                if (name == "") name = "index.html";
                var file = Path.Combine(GameDir, name);
                if (name.Contains("..") || name.Contains('/') || !File.Exists(file))
                {
                    ctx.Response.StatusCode = 404;
                    return;
                }
                // Spillet peger på https://stjaerspillet.dk; i testen er portalen på portal.stjaerspil.test.
                var portal = $"http://portal.{Domain}:{ctx.Request.Host.Port}";
                var body = (await File.ReadAllTextAsync(file)).Replace("https://stjaerspillet.dk", portal);
                ctx.Response.ContentType = Path.GetExtension(file) switch
                {
                    ".js" => "text/javascript; charset=utf-8",
                    ".css" => "text/css; charset=utf-8",
                    _ => "text/html; charset=utf-8",
                };
                await ctx.Response.WriteAsync(body);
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
