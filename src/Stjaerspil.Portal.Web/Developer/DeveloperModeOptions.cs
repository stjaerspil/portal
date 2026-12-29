namespace Stjaerspil.Portal.Web.Developer;

/// <summary>Developer mode på bykortet. Bindes fra sektionen "DeveloperMode".</summary>
public sealed class DeveloperModeOptions
{
    public const string SectionName = "DeveloperMode";

    /// <summary>Fire cifre (DeveloperMode__Code). Kun i serverens miljø, aldrig i repoet. Mangler den, findes developer mode ikke.</summary>
    public string? Code { get; set; }
}
