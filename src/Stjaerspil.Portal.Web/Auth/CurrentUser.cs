using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Web.Auth;

/// <summary>Den indloggede konto og den aktive profil for denne forespørgsel.</summary>
public sealed class CurrentUser(IHttpContextAccessor http, ProfileService profiles, PortalCookies cookies)
{
    private bool _loaded;
    private Profile? _profile;

    public bool IsLoggedIn => AccountId is not null;
    public Guid? AccountId => http.HttpContext?.User.GetAccountId();
    public bool IsAdmin => http.HttpContext?.User.IsInRole(PortalClaims.AdminRole) == true;

    /// <summary>
    /// Den valgte profil på denne enhed, ellers kontoens egen. Null hvis ingen profil er oprettet endnu,
    /// eller hvis den valgte profil er slettet (så et barns enhed ikke pludselig spiller som den voksne).
    /// </summary>
    public async Task<Profile?> GetActiveProfileAsync(CancellationToken ct)
    {
        if (_loaded) return _profile;
        _loaded = true;
        if (AccountId is not { } accountId || http.HttpContext is not { } ctx) return null;

        var all = await profiles.GetProfilesAsync(accountId, ct);
        var chosen = cookies.GetActiveProfileId(ctx.Request, accountId);
        _profile = chosen is { } id
            ? all.FirstOrDefault(p => p.Id == id)
            : all.FirstOrDefault(p => p.IsOwner) ?? all.FirstOrDefault();
        return _profile;
    }
}
