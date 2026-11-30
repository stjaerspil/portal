using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

public partial class ProfileTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 60000000;
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();

    private async Task<HttpClient> LoginWithOwnProfileAsync(string phone)
    {
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);
        await client.PostFormAsync("/profil/ny", new Dictionary<string, string> { ["FirstName"] = "Martin", ["Avatar"] = "bear" }, Ct);
        return client;
    }

    private Task<HttpResponseMessage> AddChildAsync(HttpClient client, string name, string avatar = "unicorn") =>
        client.PostFormAsync("/profil/barn", new Dictionary<string, string>
        {
            ["FirstName"] = name,
            ["Avatar"] = avatar,
            ["BirthYear"] = "2018",
        }, Ct);

    [Fact]
    public async Task Parallel_child_inserts_never_exceed_the_limit()
    {
        var phone = NewPhone();
        await LoginWithOwnProfileAsync(phone);
        Guid accountId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            accountId = (await db.Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct)).Id;
        }

        var tasks = Enumerable.Range(0, 15).Select(async i =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<Stjaerspil.Portal.Application.Accounts.ProfileService>();
            return (await service.AddChildProfileAsync(accountId, $"Barn{i}", "fox", null, false, Ct)).Status;
        });
        var results = await Task.WhenAll(tasks);

        Assert.Equal(10, results.Count(r => r == Stjaerspil.Portal.Application.Accounts.AddChildStatus.Added));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            Assert.Equal(10, await db.Profiles.CountAsync(p => p.AccountId == accountId && !p.IsOwner, Ct));
        }
    }

    [Fact]
    public async Task Own_profile_page_says_it_is_for_the_adult()
    {
        var phone = NewPhone();
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);

        var html = await client.GetStringAsync("/profil/ny", Ct);
        Assert.Contains("Din egen profil", html);
        Assert.Contains("den voksne", html);
        Assert.Contains("Dit fornavn eller kaldenavn", html);
        Assert.DoesNotContain("Barnets", html);
    }

    [Fact]
    public async Task Child_page_says_it_is_for_the_child()
    {
        var client = await LoginWithOwnProfileAsync(NewPhone());
        var html = await client.GetStringAsync("/profil/barn?foerste=1", Ct);
        Assert.Contains("Tilføj et barn", html);
        Assert.Contains("Barnets fornavn eller kaldenavn", html);
        Assert.Contains("Barnets navn må vises", html);
        Assert.Contains("Spring over", html);
    }

    [Fact]
    public async Task Adult_can_add_children_and_switch_player_without_logging_in_again()
    {
        var phone = NewPhone();
        var client = await LoginWithOwnProfileAsync(phone);

        var added = await AddChildAsync(client, "Ida");
        Assert.Equal("/profil/vaelg", added.Headers.Location?.ToString());
        await AddChildAsync(client, "Bo", "dragon");

        var choose = await client.GetStringAsync("/profil/vaelg", Ct);
        Assert.Contains("Martin", choose);
        Assert.Contains("Ida", choose);
        Assert.Contains("Bo", choose);

        Guid idaId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            var account = await db.Accounts.Include(a => a.Profiles).SingleAsync(a => a.Phone == "+45" + phone, Ct);
            Assert.Equal(3, account.Profiles.Count);
            Assert.Single(account.Profiles, p => p.IsOwner);
            idaId = account.Profiles.Single(p => p.FirstName == "Ida").Id;
        }

        var switched = await client.PostFormAsync("/profil/vaelg",
            new Dictionary<string, string> { ["profileId"] = idaId.ToString() }, Ct);
        Assert.Equal("/", switched.Headers.Location?.ToString());

        var front = await client.GetStringAsync("/", Ct);
        Assert.Matches("who-name\">Ida<", front);
    }

    [Fact]
    public async Task Cannot_select_another_accounts_profile()
    {
        var victim = await LoginWithOwnProfileAsync(NewPhone());
        await AddChildAsync(victim, "Hemmelig");
        Guid foreignId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            foreignId = (await db.Profiles.FirstAsync(p => p.FirstName == "Hemmelig", Ct)).Id;
        }

        var attacker = await LoginWithOwnProfileAsync(NewPhone());
        await attacker.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = foreignId.ToString() }, Ct);

        var front = await attacker.GetStringAsync("/", Ct);
        Assert.DoesNotContain("Hemmelig", front);
        Assert.Matches("who-name\">Martin<", front);
    }

    [Fact]
    public async Task Child_page_requires_own_profile_first()
    {
        var phone = NewPhone();
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);

        // Først "Hvem spiller?", som sender videre til den voksnes egen profil.
        var response = await client.GetAsync("/profil/barn", Ct);
        Assert.Equal("/profil/vaelg?tilbage=%2Fprofil%2Fbarn", response.Headers.Location?.ToString());
        var next = await client.GetAsync(response.Headers.Location, Ct);
        Assert.StartsWith("/profil/ny", next.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Child_without_name_gets_danish_error()
    {
        var client = await LoginWithOwnProfileAsync(NewPhone());
        var response = await AddChildAsync(client, " ");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Skriv barnets navn.", await response.Content.ReadAsStringAsync(Ct));
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();
}
