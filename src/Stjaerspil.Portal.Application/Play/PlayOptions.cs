namespace Stjaerspil.Portal.Application.Play;

public sealed class PlayOptions
{
    public const string SectionName = "Play";

    /// <summary>
    /// Højst så mange hilsner fra én spiller til ét vindue pr. dansk døgn (og aldrig to af samme art).
    /// 1 i dag: ét hjerte, én blomst eller én hjælp pr. besøg. Hæves, når fx en vejbod skal kunne bruges samme dag.
    /// </summary>
    public int MaxGreetingsPerShowcasePerDay { get; set; } = 1;

    /// <summary>Højst så mange hilsner fra én spiller i alt pr. dansk døgn (mod misbrug).</summary>
    public int MaxGreetingsPerSenderPerDay { get; set; } = 200;
}
