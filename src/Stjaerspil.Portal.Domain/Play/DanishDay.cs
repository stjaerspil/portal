namespace Stjaerspil.Portal.Domain.Play;

/// <summary>Døgnet som børnene oplever det: datoen i Danmark (ikke UTC), så "én gang om dagen" skifter ved midnat.</summary>
public static class DanishDay
{
    private static readonly TimeZoneInfo Zone = Find();

    public static DateOnly Of(DateTimeOffset time) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, Zone).DateTime);

    private static TimeZoneInfo Find()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // Uden tidszonedata på maskinen: UTC. Døgnet skifter så kl. 01 eller 02 dansk tid.
            return TimeZoneInfo.Utc;
        }
    }
}
