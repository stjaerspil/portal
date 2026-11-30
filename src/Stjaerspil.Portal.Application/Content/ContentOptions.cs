namespace Stjaerspil.Portal.Application.Content;

public sealed class ContentOptions
{
    public const string SectionName = "Content";

    /// <summary>Højst så mange nye ting pr. profil pr. døgn (mod misbrug; der er ikke noget loft over hvor mange der venter).</summary>
    public int MaxNewPerProfilePerDay { get; set; } = 30;

    /// <summary>Admin får højst én SMS om ventende indhold pr. dette interval.</summary>
    public TimeSpan AdminNoticeInterval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Adresse i admin-SMS'en.</summary>
    public string AdminUrl { get; set; } = "https://stjaerspillet.dk/admin";
}
