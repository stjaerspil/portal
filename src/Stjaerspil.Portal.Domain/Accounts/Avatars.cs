namespace Stjaerspil.Portal.Domain.Accounts;

/// <summary>
/// Dyrene i figurbyggeren, i samme rækkefølge som tegnekoden (tools/figur/figur.mjs). Ingen uploads.
/// Profilen gemmer figurens nøgle (<see cref="Figur"/>); emoji gives stadig til ældre spil.
/// </summary>
public static class Avatars
{
    public static readonly IReadOnlyList<Avatar> All =
    [
        new("fox", "🦊", "Ræv"),
        new("bear", "🐻", "Bjørn"),
        new("cat", "🐱", "Kat"),
        new("dog", "🐶", "Hund"),
        new("rabbit", "🐰", "Kanin"),
        new("frog", "🐸", "Frø"),
        new("owl", "🦉", "Ugle"),
        new("lion", "🦁", "Løve"),
        new("panda", "🐼", "Panda"),
        new("unicorn", "🦄", "Enhjørning"),
        new("dragon", "🐲", "Drage"),
        new("robot", "🤖", "Robot"),
        new("cow", "🐮", "Ko"),
        new("pig", "🐷", "Gris"),
        new("horse", "🐴", "Hest"),
        new("penguin", "🐧", "Pingvin"),
        new("dino", "🦖", "Dino"),
        new("squirrel", "🐿️", "Egern"),
        new("seal", "🦭", "Sæl"),
        new("tiger", "🐯", "Tiger"),
    ];

    /// <summary>Er nøglen en gyldig figur? Både nye nøgler ("fox-2-1-0-5") og gamle ("fox").</summary>
    public static bool IsValid(string? key) => Figur.TryParse(key, out _);

    /// <summary>Figurens dyr. Ukendte nøgler giver ræven.</summary>
    public static Avatar Get(string key) => Figur.TryParse(key, out var f) ? All[f.Dyr] : All[0];

    /// <summary>Adressen på figurens billede, fx "/figur/fox-2-1-0-5.svg". Ukendte nøgler giver ræven.</summary>
    public static string Url(string key) => $"/figur/{(Figur.TryParse(key, out var f) ? f.Noegle : "fox-0-0-0-0")}.svg";
}

public sealed record Avatar(string Key, string Emoji, string Name);
