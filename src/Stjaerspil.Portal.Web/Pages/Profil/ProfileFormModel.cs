using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Web.Pages.Profil;

/// <summary>Fælles felter for "din egen profil" og "tilføj et barn". Teksterne gør det tydeligt, hvem profilen er til.</summary>
public abstract class ProfileFormModel : PageModel
{
    [BindProperty] public string? FirstName { get; set; }
    [BindProperty] public string? Avatar { get; set; }
    [BindProperty] public int? BirthYear { get; set; }
    [BindProperty] public bool NameMayBeShown { get; set; }
    public string? Error { get; protected set; }

    public abstract bool IsChild { get; }
    public string NameLabel => IsChild ? "Barnets fornavn eller kaldenavn" : "Dit fornavn eller kaldenavn";
    public string AvatarLabel => IsChild ? "Barnets figur" : "Din figur";
    public string YearLabel => IsChild ? "Barnets fødselsår (frivilligt)" : "Dit fødselsår (frivilligt)";
    public string ShowNameLabel => IsChild ? "Barnets navn må vises for andre spillere" : "Mit navn må vises for andre spillere";

    protected bool Validate()
    {
        var name = FirstName?.Trim() ?? "";
        if (name.Length is 0 or > Profile.MaxNameLength) Error = IsChild ? "Skriv barnets navn." : "Skriv dit navn.";
        else if (!Avatars.IsValid(Avatar)) Error = "Vælg en figur.";
        return Error is null;
    }
}
