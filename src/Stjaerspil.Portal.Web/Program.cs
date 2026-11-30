using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.WebEncoders;
using Stjaerspil.Portal.Application;
using Stjaerspil.Portal.Infrastructure;
using Stjaerspil.Portal.Web.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PortalOptions>(builder.Configuration.GetSection(PortalOptions.SectionName));
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRazorPages();
// Skriv æ, ø og å direkte i HTML i stedet for &#xE6; osv.
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(365));
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    // Coolify (Traefik) terminerer TLS foran containeren, og containeren kan kun nås gennem den.
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    var h = context.Response.Headers;
    h.XContentTypeOptions = "nosniff";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
    h.XFrameOptions = "DENY";
    h.ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' data:; style-src 'self'; script-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    await next(context);
});
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Fejl");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Fejl", "?kode={0}");
app.UseCanonicalHost();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

// /health/live: processen kører. /health: også databasen svarer (bruges af Coolify).
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

app.Run();

public partial class Program;
