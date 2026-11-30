using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Web.Auth;

namespace Stjaerspil.Portal.Web.Pages.Profil;

/// <summary>
/// Voksen-spørgsmål før der skiftes fra et barn til den voksne på samme enhed. Et regnestykke, som børn
/// på 7-8 år ikke kan læse/regne; svaret ligger krypteret og tidsbegrænset i formularen.
/// </summary>
[Authorize]
public sealed class VoksenModel(ProfileService profiles, PortalCookies cookies, IDataProtectionProvider dp) : PortalPageModel
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    private readonly ITimeLimitedDataProtector _protector = dp.CreateProtector("stj.adult-check.v1").ToTimeLimitedDataProtector();

    public int A { get; private set; }
    public int B { get; private set; }
    public string Token { get; private set; } = "";
    public bool Wrong { get; private set; }

    public void OnGet() => NewQuestion();

    public async Task<IActionResult> OnPostAsync(string? token, string? answer, CancellationToken ct)
    {
        var accountId = User.GetAccountId()!.Value;
        if (Check(token, answer, accountId)
            && (await profiles.GetProfilesAsync(accountId, ct)).FirstOrDefault(p => p.IsOwner) is { } owner)
        {
            cookies.SetActiveProfile(Response, accountId, owner.Id);
            return RedirectToReturnOr("/");
        }
        Wrong = true;
        NewQuestion();
        return Page();
    }

    private void NewQuestion()
    {
        A = RandomNumberGenerator.GetInt32(6, 10);
        B = RandomNumberGenerator.GetInt32(12, 20);
        Token = _protector.Protect($"{User.GetAccountId()}|{A * B}", Lifetime);
    }

    private bool Check(string? token, string? answer, Guid accountId)
    {
        if (string.IsNullOrEmpty(token) || !int.TryParse(answer?.Trim(), out var given)) return false;
        try
        {
            var parts = _protector.Unprotect(token).Split('|');
            return parts.Length == 2 && parts[0] == accountId.ToString() && parts[1] == given.ToString();
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
