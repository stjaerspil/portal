using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

public partial class ProfileTests
{
    [Fact]
    public async Task Child_figure_is_built_from_the_five_layers()
    {
        var phone = NewPhone();
        var client = await LoginWithOwnProfileAsync(phone);

        var html = await client.GetStringAsync("/profil/barn", Ct);
        Assert.Contains("data-figurbygger", html);
        Assert.Equal(20, html.Split("name=\"FigurDyr\"").Length - 1);
        Assert.Contains("/js/figurbygger.", html); // med fingeraftryk

        var svar = await client.PostFormAsync("/profil/barn", new Dictionary<string, string>
        {
            ["FirstName"] = "Ida",
            ["FigurDyr"] = "penguin",
            ["FigurFarve"] = "7",
            ["FigurPynt"] = "8",
            ["FigurTing"] = "6",
            ["FigurBund"] = "6",
        }, Ct);
        Assert.Equal(HttpStatusCode.Redirect, svar.StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            var acc = await db.Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct);
            Assert.Equal("penguin-7-8-6-6", (await db.Profiles.SingleAsync(p => p.AccountId == acc.Id && p.FirstName == "Ida", Ct)).Avatar);
        }
        Assert.Contains("/figur/penguin-7-8-6-6.svg", await client.GetStringAsync("/min-side", Ct));
    }

    [Fact]
    public async Task Unknown_figure_parts_are_rejected()
    {
        var client = await LoginWithOwnProfileAsync(NewPhone());
        var svar = await client.PostFormAsync("/profil/barn", new Dictionary<string, string>
        {
            ["FirstName"] = "Ida",
            ["FigurDyr"] = "penguin",
            ["FigurPynt"] = "99",
        }, Ct);
        Assert.Equal(HttpStatusCode.OK, svar.StatusCode);
        Assert.Contains("Vælg en figur.", await svar.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Figure_image_is_served_and_cached()
    {
        var client = factory.CreateBrowser();
        var svar = await client.GetAsync("/figur/fox-2-1-0-5.svg", Ct);
        Assert.Equal(HttpStatusCode.OK, svar.StatusCode);
        Assert.Equal("image/svg+xml", svar.Content.Headers.ContentType?.MediaType);
        Assert.Contains("immutable", svar.Headers.CacheControl?.ToString());
        Assert.StartsWith("<svg", await svar.Content.ReadAsStringAsync(Ct));

        var gammel = await client.GetAsync("/figur/fox.svg", Ct);
        Assert.Equal(HttpStatusCode.MovedPermanently, gammel.StatusCode);
        Assert.Equal("/figur/fox-0-0-0-0.svg", gammel.Headers.Location?.ToString());

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/figur/fox-9-0-0-0.svg", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/figur/ukendt.svg", Ct)).StatusCode);
    }
}
