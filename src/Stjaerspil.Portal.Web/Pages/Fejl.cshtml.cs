using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Stjaerspil.Portal.Web.Pages;

[IgnoreAntiforgeryToken]
public sealed class FejlModel : PageModel
{
    public bool IsNotFound { get; private set; }

    public void OnGet(int? kode) => IsNotFound = kode == 404;

    public void OnPost(int? kode) => OnGet(kode);
}
