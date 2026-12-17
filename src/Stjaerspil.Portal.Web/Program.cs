using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.WebEncoders;
using Stjaerspil.Portal.Application;
using Stjaerspil.Portal.Infrastructure;
using Stjaerspil.Portal.Infrastructure.Sms;
using Stjaerspil.Portal.Web.Api;
using Stjaerspil.Portal.Web.Auth;
using Stjaerspil.Portal.Web.FrontPage;
using Stjaerspil.Portal.Web.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PortalOptions>(builder.Configuration.GetSection(PortalOptions.SectionName));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPortalAuth(builder.Configuration, builder.Environment);
builder.Services.AddGameApi();
builder.Services.Configure<FrontPageOptions>(builder.Configuration.GetSection(FrontPageOptions.SectionName));
builder.Services.AddSingleton<FrontPageGames>();
builder.Services.AddRazorPages();
// Skriv æ, ø og å direkte i HTML i stedet for &#xE6; osv.
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddHsts(o =>
{
    o.MaxAge = TimeSpan.FromDays(365);
    o.IncludeSubDomains = true; // spillene og login-cookien deler *.stjaerspillet.dk
});
// Ingen formular har brug for mere. Gem i indholdslageret og gemt spiltilstand har deres egne, højere lofter på
// endpointet (ContentApi.MaxBodyBytes og SavedStateApi.MaxBodyBytes).
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1024 * 1024);
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    // Coolify (Traefik) terminerer TLS foran containeren, og containeren kan kun nås gennem den.
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    // Stol kun på X-Forwarded-* fra private netværk (Traefik i Docker), og kun på sidste led.
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
    foreach (var net in new[] { "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "fc00::/7", "::1/128" })
        o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(net));
    o.ForwardLimit = 1;
});

var app = builder.Build();

// Værn: lokalt må der aldrig sendes rigtige SMS'er.
if (app.Environment.IsDevelopment() && app.Services.GetService<FakeSmsGateway>() is null)
    throw new InvalidOperationException("Rigtig SMS-gateway er ikke tilladt i Development. Brug Sms__Provider=Fake.");

app.UseForwardedHeaders();
// Efter login/valg af spiller sendes man tilbage til spillet; form-action skal derfor tillade spil-domænerne.
var portalOptions = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<PortalOptions>>().Value;
var formAction = string.IsNullOrWhiteSpace(portalOptions.GameDomain)
    ? "'self'"
    : $"'self' https://*.{portalOptions.GameDomain.Trim('.')}"
      + (portalOptions.AllowInsecureGameOrigins
          ? $" http://*.{portalOptions.GameDomain.Trim('.')}:* https://*.{portalOptions.GameDomain.Trim('.')}:*"
          : "");
app.Use(async (context, next) =>
{
    var h = context.Response.Headers;
    h.XContentTypeOptions = "nosniff";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
    h.XFrameOptions = "DENY";
    h.ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' data:; style-src 'self'; script-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action " + formAction + "; frame-ancestors 'none'";
    await next(context);
});
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Fejl");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Fejl", "?kode={0}");
app.UseCanonicalHost();

app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapGameApi();
app.MapSeo();

// /health/live: processen kører. /health: også databasen svarer (bruges af Coolify).
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

// Kun lokalt med falsk SMS-gateway: se de "sendte" SMS'er, så login kan testes uden rigtige SMS'er.
if (app.Environment.IsDevelopment() && app.Services.GetService<FakeSmsGateway>() is { } fakeSms)
{
    app.MapGet("/dev/sms", () => Results.Json(fakeSms.Messages.Reverse()));
}

app.Run();

public partial class Program;
