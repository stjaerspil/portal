using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Slet;

/// <summary>Trin 1 af sletning: vis hvad der slettes, og send en kode på SMS til den voksnes nummer.</summary>
[Authorize]
[AdultOnly]
[EnableRateLimiting(AuthSetup.DeleteRateLimit)]
public sealed class IndexModel(AccountService accounts, LoginService login, PortalCookies cookies) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "profil")]
    public Guid? ProfileId { get; set; }

    [BindProperty(SupportsGet = true, Name = "konto")]
    public string? AccountParam { get; set; }

    public bool DeletesAccount => AccountParam == "1";
    public Profile? Child { get; private set; }
    public int ProfileCount { get; private set; }
    public string MaskedPhone { get; private set; } = "";
    public string? Error { get; private set; }

    private async Task<bool> LoadAsync(CancellationToken ct)
    {
        var account = await accounts.GetAsync(User.GetAccountId()!.Value, ct);
        if (account is null) return false;
        MaskedPhone = PhoneNumber.Parse(account.Phone).Masked;
        ProfileCount = account.Profiles.Count;
        if (DeletesAccount) return true;
        Child = account.Profiles.FirstOrDefault(p => p.Id == ProfileId && !p.IsOwner);
        return Child is not null;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct) =>
        await LoadAsync(ct) ? Page() : Redirect("/min-side");

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await LoadAsync(ct)) return Redirect("/min-side");
        var accountId = User.GetAccountId()!.Value;
        var result = await login.RequestDeleteCodeAsync(accountId, DeletesAccount, IpKey.For(HttpContext.Connection.RemoteIpAddress), ct);
        switch (result.Status)
        {
            case RequestCodeStatus.Sent:
                cookies.SetPendingDelete(Response, new(result.CodeId!.Value, accountId, DeletesAccount ? null : Child!.Id));
                return Redirect("/slet/kode");
            case RequestCodeStatus.TooManyRequests:
                Error = "Der er sendt for mange koder. Prøv igen om lidt.";
                break;
            default:
                Error = "Vi kunne ikke sende en SMS lige nu. Prøv igen senere.";
                break;
        }
        return Page();
    }
}
