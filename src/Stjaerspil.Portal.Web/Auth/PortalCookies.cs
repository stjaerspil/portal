using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application;
using Stjaerspil.Portal.Application.Login;

namespace Stjaerspil.Portal.Web.Auth;

/// <summary>Krypterede hjælpe-cookies: valgt profil (6 mdr.) og igangværende login (10 min.).</summary>
public sealed class PortalCookies(IDataProtectionProvider dp, IOptions<PortalOptions> portal, IOptions<LoginOptions> login, IHostEnvironment env)
{
    public const string ProfileCookie = "stj_profil";
    public const string PendingLoginCookie = "stj_kode";
    public const string PendingDeleteCookie = "stj_slet";

    private readonly IDataProtector _profile = dp.CreateProtector("stj.profile.v1");
    private readonly IDataProtector _pending = dp.CreateProtector("stj.pending-login.v1");
    private readonly IDataProtector _delete = dp.CreateProtector("stj.pending-delete.v1");

    public sealed record PendingLogin(Guid CodeId, string MaskedPhone, bool WantsUpdates, string? ReturnUrl = null);

    public Guid? GetActiveProfileId(HttpRequest request, Guid accountId)
    {
        if (!request.Cookies.TryGetValue(ProfileCookie, out var value)) return null;
        try
        {
            var parts = _profile.Unprotect(value).Split(':');
            return parts.Length == 2 && Guid.TryParse(parts[0], out var acc) && acc == accountId && Guid.TryParse(parts[1], out var p)
                ? p : null;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }

    public void SetActiveProfile(HttpResponse response, Guid accountId, Guid profileId) =>
        response.Cookies.Append(ProfileCookie, _profile.Protect($"{accountId}:{profileId}"),
            Options(login.Value.SessionLifetime, shared: true));

    public void ClearActiveProfile(HttpResponse response) =>
        response.Cookies.Delete(ProfileCookie, Options(TimeSpan.Zero, shared: true));

    public PendingLogin? GetPendingLogin(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(PendingLoginCookie, out var value)) return null;
        try
        {
            return JsonSerializer.Deserialize<PendingLogin>(_pending.Unprotect(value));
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }

    public void SetPendingLogin(HttpResponse response, PendingLogin pending) =>
        response.Cookies.Append(PendingLoginCookie, _pending.Protect(JsonSerializer.Serialize(pending)),
            Options(TimeSpan.FromMinutes(10), shared: false));

    public void ClearPendingLogin(HttpResponse response) =>
        response.Cookies.Delete(PendingLoginCookie, Options(TimeSpan.Zero, shared: false));

    /// <summary>Igangværende sletning: hvilken kode og hvad den sletter (en børneprofil, eller hele kontoen når ProfileId er null).</summary>
    public sealed record PendingDelete(Guid CodeId, Guid AccountId, Guid? ProfileId);

    public PendingDelete? GetPendingDelete(HttpRequest request, Guid accountId)
    {
        if (!request.Cookies.TryGetValue(PendingDeleteCookie, out var value)) return null;
        try
        {
            var pending = JsonSerializer.Deserialize<PendingDelete>(_delete.Unprotect(value));
            return pending?.AccountId == accountId ? pending : null;
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }

    public void SetPendingDelete(HttpResponse response, PendingDelete pending) =>
        response.Cookies.Append(PendingDeleteCookie, _delete.Protect(JsonSerializer.Serialize(pending)),
            Options(TimeSpan.FromMinutes(10), shared: false));

    public void ClearPendingDelete(HttpResponse response) =>
        response.Cookies.Delete(PendingDeleteCookie, Options(TimeSpan.Zero, shared: false));

    public CookieOptions Options(TimeSpan maxAge, bool shared) => new()
    {
        HttpOnly = true,
        Secure = !env.IsDevelopment(),
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Domain = shared && !string.IsNullOrWhiteSpace(portal.Value.CookieDomain) ? portal.Value.CookieDomain : null,
        MaxAge = maxAge > TimeSpan.Zero ? maxAge : null,
        IsEssential = true,
    };
}
