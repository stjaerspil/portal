namespace Stjaerspil.Portal.Application;

/// <summary>Portalens faste opsætning. Bindes fra sektionen "Portal".</summary>
public sealed class PortalOptions
{
    public const string SectionName = "Portal";

    /// <summary>Portalens kanoniske værtsnavn, fx "stjaerspillet.dk". Tomt = ingen omdirigering.</summary>
    public string CanonicalHost { get; set; } = "";

    /// <summary>Værtsnavne som omdirigeres permanent til <see cref="CanonicalHost"/>, fx "www.stjaerspillet.dk".</summary>
    public string[] RedirectHosts { get; set; } = [];

    /// <summary>Cookie-domæne for login, fx ".stjaerspillet.dk", så login gælder alle spil. Tomt = kun denne vært.</summary>
    public string CookieDomain { get; set; } = "";

    /// <summary>Spil ligger på https://&lt;navn&gt;.<see cref="GameDomain"/>. Kun de oprindelser må kalde spil-API'et og bruges som "tilbage"-adresse.</summary>
    public string GameDomain { get; set; } = "";

    /// <summary>Kun til lokal udvikling og test: tillad også http og andre porte for spil-oprindelser.</summary>
    public bool AllowInsecureGameOrigins { get; set; }
}
