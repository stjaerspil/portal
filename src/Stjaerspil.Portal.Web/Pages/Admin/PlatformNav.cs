using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Web.Pages.Admin;

/// <summary>Valget mellem alle platforme og én af dem på Statistik og Runder.</summary>
/// <param name="Chosen">Null: alle.</param>
public sealed record PlatformNav(string Path, string? Chosen)
{
    public static readonly IReadOnlyList<(string? Key, string Name)> Choices =
        [(null, "Alle"), (Platform.Web, "Hjemmeside"), (Platform.IPad, "iPad"), (Platform.IPhone, "iPhone")];

    /// <summary>Et ukendt valg er alle.</summary>
    public static string? Known(string? key) => Choices.Any(c => c.Key == key) ? key : null;
    public static string Name(string key) => Choices.Single(c => c.Key == key).Name;

    public string Url(string? key) => key is null ? Path : $"{Path}{(Path.Contains('?') ? '&' : '?')}platform={key}";
}
