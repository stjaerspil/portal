using System.Security.Claims;

namespace Stjaerspil.Portal.Web.Auth;

public static class PortalClaims
{
    public const string Scheme = "stj";
    public const string AccountId = "sub";
    public const string SessionId = "sid";
    public const string AdminRole = "admin";

    public static ClaimsPrincipal Create(Guid accountId, Guid sessionId, bool isAdmin)
    {
        var claims = new List<Claim>
        {
            new(AccountId, accountId.ToString()),
            new(SessionId, sessionId.ToString()),
        };
        if (isAdmin) claims.Add(new(ClaimTypes.Role, AdminRole));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme, AccountId, ClaimTypes.Role));
    }

    public static Guid? GetAccountId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(AccountId), out var id) ? id : null;

    public static Guid? GetSessionId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(SessionId), out var id) ? id : null;
}
