using Stjaerspil.Portal.Application.Admin;
using Stjaerspil.Portal.Domain.Login;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>SMS-forbrug det seneste døgn og de seneste 30 dage, fordelt på slags og status.</summary>
public sealed class SmsModel(AdminService admin) : AdminPageModel
{
    public SmsUsage Usage { get; private set; } = new(0, 0, []);

    public async Task OnGetAsync(CancellationToken ct) => Usage = await admin.SmsUsageAsync(ct);

    public static string KindText(SmsKind kind) => kind switch
    {
        SmsKind.LoginCode => "Loginkode",
        SmsKind.DeleteCode => "Slettekode",
        SmsKind.AdminNotice => "Besked til admin",
        _ => kind.ToString(),
    };

    public static string StatusText(SmsStatus status) => status switch
    {
        SmsStatus.Sent => "Sendt",
        SmsStatus.Failed => "Fejlet",
        SmsStatus.Pending => "Under afsendelse",
        SmsStatus.Skipped => "Ikke sendt",
        _ => status.ToString(),
    };
}
