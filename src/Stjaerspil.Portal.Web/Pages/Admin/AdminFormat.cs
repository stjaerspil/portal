using System.Globalization;

namespace Stjaerspil.Portal.Web.Pages.Admin;

public static class AdminFormat
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
    private static readonly TimeZoneInfo? Copenhagen = Find();

    private static TimeZoneInfo? Find()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen"); }
        catch (TimeZoneNotFoundException) { return null; }
    }

    /// <summary>Fx "tor. 24. dec.".</summary>
    public static string Day(DateOnly day) => day.ToString("ddd d. MMM", Danish);

    /// <summary>Dansk tid (eller UTC hvis tidszonen mangler i containeren).</summary>
    public static string Time(DateTimeOffset? value) => value is not { } v
        ? "–"
        : Copenhagen is null
            ? v.ToUniversalTime().ToString("d. MMM yyyy HH:mm", Danish) + " UTC"
            : TimeZoneInfo.ConvertTime(v, Copenhagen).ToString("d. MMM yyyy HH:mm", Danish);
}
