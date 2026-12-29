namespace Stjaerspil.Portal.Web.FrontPage;

/// <summary>Forsidens spil. Bindes fra sektionen "FrontPage", så et nyt spil kan tilføjes uden kodeændring.</summary>
public sealed class FrontPageOptions
{
    public const string SectionName = "FrontPage";

    /// <summary>Spil der åbnes fra et sted på kortet, fx FrontPage__Games__0__Place=tavernaen.</summary>
    public List<GameLink> Games { get; set; } = [];
}

/// <summary>Et spil på kortet: stedet (bygningen), navnet og adressen.</summary>
public sealed class GameLink
{
    /// <summary>Et af stederne i <see cref="FrontPageGames.Places"/>, fx "kirken".</summary>
    public string Place { get; set; } = "";

    /// <summary>Spillets navn. Læses op af skærmlæsere og vises, hvis kortet ikke kan tegnes.</summary>
    public string Name { get; set; } = "";

    /// <summary>Lokal sti til spillet, fx "/spil/kirken/" (med skråstreg til sidst). Et gammelt spil-subdomæne (https://navn.stjaerspillet.dk) virker også.</summary>
    public string Url { get; set; } = "";

    /// <summary>Den, der har fået idéen til spillet og skal nævnes på "Alle spil". Et barns navn må kun stå her og aldrig i repoet, der er offentligt.</summary>
    public string? IdeaBy { get; set; }
}
