namespace Stjaerspil.Portal.Domain.Play;

/// <summary>Hvor der blev spillet. I databasen er hjemmesiden tom (null), så alt fra før appen passer af sig selv.</summary>
public static class Platform
{
    public const int MaxLength = 16;
    /// <summary>Kun til valget i admin. Gemmes aldrig.</summary>
    public const string Web = "web";
    public const string IPad = "ipad";
    public const string IPhone = "iphone";

    /// <summary>Længere tilbage tager portalen ikke imod noget, appen har gemt uden net.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    public static bool IsApp(string? platform) => platform is IPad or IPhone;
    public static bool IsValidAge(int seconds) => seconds >= 0 && seconds <= MaxAge.TotalSeconds;
}
