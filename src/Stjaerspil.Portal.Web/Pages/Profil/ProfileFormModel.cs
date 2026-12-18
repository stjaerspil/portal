using Microsoft.AspNetCore.Mvc;
using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Web.Pages.Profil;

/// <summary>Fælles felter for "din egen profil" og "tilføj et barn". Teksterne gør det tydeligt, hvem profilen er til.</summary>
public abstract class ProfileFormModel : PortalPageModel
{
    [BindProperty] public string? FirstName { get; set; }
    [BindProperty] public string? Avatar { get; set; }
    [BindProperty] public int? BirthYear { get; set; }
    [BindProperty] public bool NameMayBeShown { get; set; }

    // Figurbyggerens fem lag. Sendes de, bygges Avatar af dem; ellers bruges Avatar direkte (fx "fox").
    [BindProperty] public string? FigurDyr { get; set; }
    [BindProperty] public int? FigurFarve { get; set; }
    [BindProperty] public int? FigurPynt { get; set; }
    [BindProperty] public int? FigurTing { get; set; }
    [BindProperty] public int? FigurBund { get; set; }

    private Figur? _figur;

    /// <summary>Figuren, byggeren viser. En ny profil får en tilfældig figur at starte fra.</summary>
    public Figur Figur => _figur ??= Figur.TryParse(Avatar, out var f) ? f : Figur.Tilfaeldig(Random.Shared);

    /// <summary>Må det, profilen bygger i spillene (fx gården), ses af andre spillere? Slået til fra start.</summary>
    [BindProperty] public bool ShowcaseVisible { get; set; } = true;
    public string? Error { get; protected set; }

    public abstract bool IsChild { get; }
    public string NameLabel => IsChild ? "Barnets fornavn eller kaldenavn" : "Dit fornavn eller kaldenavn";
    public string AvatarLabel => IsChild ? "Barnets figur" : "Din figur";
    public string YearLabel => IsChild ? "Barnets fødselsår (frivilligt)" : "Dit fødselsår (frivilligt)";
    public string ShowNameLabel => IsChild ? "Barnets navn må vises for andre spillere" : "Mit navn må vises for andre spillere";

    public string ShowcaseLabel => IsChild
        ? "Det, barnet bygger i spillene (fx sin gård), må ses af andre spillere"
        : "Det, jeg bygger i spillene (fx min gård), må ses af andre spillere";

    protected bool Validate()
    {
        if (FigurDyr is not null)
            Avatar = $"{FigurDyr}-{FigurFarve ?? 0}-{FigurPynt ?? 0}-{FigurTing ?? 0}-{FigurBund ?? 0}";
        var name = FirstName?.Trim() ?? "";
        if (name.Length is 0 or > Profile.MaxNameLength) Error = IsChild ? "Skriv barnets navn." : "Skriv dit navn.";
        else if (!Avatars.IsValid(Avatar)) Error = "Vælg en figur.";
        return Error is null;
    }
}
