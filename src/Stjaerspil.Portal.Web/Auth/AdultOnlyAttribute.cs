using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Stjaerspil.Portal.Web.Auth;

/// <summary>
/// Sider kun for den voksne (Min side, ret/tilføj/slet profiler, admin): den voksnes egen profil skal være aktiv.
/// Ellers sendes man til "Hvem spiller?", hvor skift til den voksne kræver et voksen-spørgsmål.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AdultOnlyAttribute : Attribute, IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var http = context.HttpContext;
        var profile = await http.RequestServices.GetRequiredService<CurrentUser>().GetActiveProfileAsync(http.RequestAborted);
        if (profile is { IsOwner: true } || http.User.GetAccountId() is null)
        {
            await next();
            return;
        }
        // "Hvem spiller?" sender selv videre til "ny profil", hvis kontoen ingen har endnu.
        var back = Uri.EscapeDataString(http.Request.Method == HttpMethods.Get ? http.Request.Path + http.Request.QueryString : http.Request.Path.ToString());
        context.Result = new RedirectResult("/profil/vaelg?tilbage=" + back);
    }
}
