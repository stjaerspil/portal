namespace Stjaerspil.Portal.Domain.Accounts;

/// <summary>Fast sæt af figurer. Ingen uploads. Nøglen (ASCII) gemmes og gives til spillene; visningen ligger i frontend/spil.</summary>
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
    ];

    public static bool IsValid(string? key) => key is not null && All.Any(a => a.Key == key);

    public static Avatar Get(string key) => All.FirstOrDefault(a => a.Key == key) ?? All[0];
}

public sealed record Avatar(string Key, string Emoji, string Name);
