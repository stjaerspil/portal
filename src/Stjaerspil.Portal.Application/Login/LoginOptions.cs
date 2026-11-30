namespace Stjaerspil.Portal.Application.Login;

public sealed class LoginOptions
{
    public const string SectionName = "Login";

    public int CodeLength { get; set; } = 6;
    public TimeSpan CodeLifetime { get; set; } = TimeSpan.FromMinutes(5);
    public int MaxAttempts { get; set; } = 5;
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromDays(180);

    public int MaxSmsPerPhonePerHour { get; set; } = 3;
    public int MaxSmsPerPhonePerDay { get; set; } = 10;
    public int MaxSmsPerIpPerDay { get; set; } = 10;
    public int MaxSmsPerDay { get; set; } = 200;

    /// <summary>Generel grænse for forespørgsler til login-siderne pr. IP pr. 10 minutter.</summary>
    public int MaxRequestsPerIpPer10Minutes { get; set; } = 30;

    /// <summary>Mobilnumre med rollen admin. Sættes som env Login__AdminPhones__0 osv. i Coolify.</summary>
    public string[] AdminPhones { get; set; } = [];

    /// <summary>
    /// Når sand, sendes login-SMS kun til admin-numre. Bruges indtil SMS-login er godkendt til alle.
    /// Andre får samme svar, men ingen SMS.
    /// </summary>
    public bool SmsOnlyToAdmins { get; set; }

    /// <summary>Højst så mange forkerte koder pr. nummer pr. IP pr. døgn, på tværs af koder. Derefter sendes ingen nye koder.</summary>
    public int MaxFailedAttemptsPerPhonePerDay { get; set; } = 10;

    /// <summary>Højst så mange forkerte koder pr. nummer pr. døgn fra alle IP'er tilsammen.</summary>
    public int MaxFailedAttemptsPerPhonePerDayAllIps { get; set; } = 30;

    public bool IsAdminPhone(string phone) =>
        AdminPhones.Any(a => Domain.Accounts.PhoneNumber.TryParse(a, out var p) && p.Value == phone);
}

public sealed class SmsOptions
{
    public const string SectionName = "Sms";

    /// <summary>"Fake" (standard) eller "Inmobile".</summary>
    public string Provider { get; set; } = "Fake";

    /// <summary>Afsendernavn, 3-11 tegn.</summary>
    public string Sender { get; set; } = "StjaerSpil";

    /// <summary>Domæne til automatisk udfyldning af koden på iPhone/Android ("@domæne #kode").</summary>
    public string AutofillDomain { get; set; } = "stjaerspillet.dk";
}
