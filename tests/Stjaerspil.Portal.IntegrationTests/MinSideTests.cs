using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Domain.Login;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Min side: ret profiler, nyheder til/fra, og sletning af barn eller konto med SMS-kode.</summary>
public partial class MinSideTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 80000000;
    private static string NewPhone() => Interlocked.Increment(ref _next).ToString();

    private string LastCode(string phone) => CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;

    private async Task<HttpClient> SignUpAsync(string phone, params string[] children)
    {
        var client = factory.CreateBrowser();
        await client.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        await client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = LastCode(phone) }, Ct);
        await client.PostFormAsync("/profil/ny", new Dictionary<string, string> { ["FirstName"] = "Martin", ["Avatar"] = "bear" }, Ct);
        foreach (var child in children)
            await client.PostFormAsync("/profil/barn", new Dictionary<string, string> { ["FirstName"] = child, ["Avatar"] = "fox" }, Ct);
        return client;
    }

    private async Task<(Guid AccountId, Dictionary<string, Guid> Profiles)> IdsAsync(string phone)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var account = await db.Accounts.Include(a => a.Profiles).SingleAsync(a => a.Phone == "+45" + phone, Ct);
        return (account.Id, account.Profiles.ToDictionary(p => p.FirstName, p => p.Id));
    }

    [Fact]
    public async Task Min_side_lists_players_and_masks_phone()
    {
        var phone = NewPhone();
        var client = await SignUpAsync(phone, "Ida", "Bo");
        var html = await client.GetStringAsync("/min-side", Ct);
        Assert.Contains("Martin", html);
        Assert.Contains("Ida", html);
        Assert.Contains("Bo", html);
        Assert.Contains("Dig (voksen)", html);
        Assert.Contains("******" + phone[^2..], html);
        Assert.DoesNotContain(phone, html);
        Assert.Equal(3, Regex.Count(html, "data-testid=\"profile-row\""));
        Assert.Equal(2, Regex.Count(html, "href=\"/slet\\?profil="));
    }

    [Fact]
    public async Task Min_side_requires_login()
    {
        var res = await factory.CreateBrowser().GetAsync("/min-side", Ct);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.StartsWith("https://stjaerspillet.dk/log-ind", res.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Updates_opt_in_can_be_toggled()
    {
        var phone = NewPhone();
        var client = await SignUpAsync(phone);
        await client.PostFormAsync("/min-side", new Dictionary<string, string> { ["wantsUpdates"] = "true" }, Ct, "/min-side?handler=Updates");
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.True((await scope.ServiceProvider.GetRequiredService<PortalDbContext>().Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct)).WantsUpdates);

        await client.PostFormAsync("/min-side", new Dictionary<string, string>(), Ct, "/min-side?handler=Updates");
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.False((await scope.ServiceProvider.GetRequiredService<PortalDbContext>().Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct)).WantsUpdates);
    }

    [Fact]
    public async Task Child_profile_can_be_edited_with_child_wording()
    {
        var phone = NewPhone();
        var client = await SignUpAsync(phone, "Ida");
        var (_, ids) = await IdsAsync(phone);

        var form = await client.GetStringAsync($"/profil/ret/{ids["Ida"]}", Ct);
        Assert.Contains("Ret barnets profil", form);
        Assert.Contains("Barnets fornavn eller kaldenavn", form);
        Assert.Contains("value=\"Ida\"", form);

        var saved = await client.PostFormAsync($"/profil/ret/{ids["Ida"]}", new Dictionary<string, string>
        {
            ["FirstName"] = "Idaline",
            ["Avatar"] = "owl",
            ["NameMayBeShown"] = "true",
        }, Ct);
        Assert.Equal("/min-side?besked=gemt", saved.Headers.Location?.ToString());
        Assert.Contains("Idaline", await client.GetStringAsync("/min-side", Ct));
    }

    [Fact]
    public async Task Other_accounts_profiles_cannot_be_edited_or_deleted()
    {
        var victim = NewPhone();
        await SignUpAsync(victim, "Ida");
        var (_, victimIds) = await IdsAsync(victim);
        var attacker = await SignUpAsync(NewPhone());

        var get = await attacker.GetAsync($"/profil/ret/{victimIds["Ida"]}", Ct);
        Assert.Equal("/min-side", get.Headers.Location?.ToString());
        var del = await attacker.GetAsync($"/slet?profil={victimIds["Ida"]}", Ct);
        Assert.Equal("/min-side", del.Headers.Location?.ToString());

        // POST direkte (med gyldig antiforgery fra egen side) ændrer heller intet.
        await attacker.PostFormAsync("/min-side", new Dictionary<string, string>
        {
            ["FirstName"] = "Hacket",
            ["Avatar"] = "robot",
        }, Ct, $"/profil/ret/{victimIds["Ida"]}");
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        Assert.Equal("Ida", (await db.Profiles.SingleAsync(p => p.Id == victimIds["Ida"], Ct)).FirstName);
    }

    [Fact]
    public async Task Own_adult_profile_cannot_be_deleted_alone()
    {
        var phone = NewPhone();
        var client = await SignUpAsync(phone);
        var (_, ids) = await IdsAsync(phone);
        var res = await client.GetAsync($"/slet?profil={ids["Martin"]}", Ct);
        Assert.Equal("/min-side", res.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Child_is_deleted_only_with_the_right_sms_code()
    {
        var phone = NewPhone();
        var client = await SignUpAsync(phone, "Ida", "Bo");
        var (_, ids) = await IdsAsync(phone);

        var confirm = await client.GetStringAsync($"/slet?profil={ids["Ida"]}", Ct);
        Assert.Contains("Slet Ida?", confirm);
        var sent = await client.PostFormAsync($"/slet?profil={ids["Ida"]}", new Dictionary<string, string>(), Ct);
        Assert.Equal("/slet/kode", sent.Headers.Location?.ToString());
        var sms = factory.Sms.LastTo("+45" + phone)!;
        Assert.Contains("SLETTE en spiller", sms.Text);
        var code = LastCode(phone);

        var wrong = await client.PostFormAsync("/slet/kode", new Dictionary<string, string> { ["Target"] = ids["Ida"].ToString(), ["Code"] = code == "000000" ? "111111" : "000000" }, Ct);
        Assert.Contains("Forkert kode. Du har 4 forsøg tilbage.", await wrong.Content.ReadAsStringAsync(Ct));

        var ok = await client.PostFormAsync("/slet/kode", new Dictionary<string, string> { ["Target"] = ids["Ida"].ToString(), ["Code"] = code }, Ct);
        Assert.Equal("/min-side?besked=slettet", ok.Headers.Location?.ToString());

        var (_, after) = await IdsAsync(phone);
        Assert.False(after.ContainsKey("Ida"));
        Assert.True(after.ContainsKey("Bo"));
        Assert.Contains("Profilen er slettet.", await client.GetStringAsync("/min-side?besked=slettet", Ct));
    }

    [Fact]
    public async Task Account_deletion_removes_phone_profiles_sessions_and_sms_log()
    {
        var phone = NewPhone();
        var client = await SignUpAsync(phone, "Ida");
        var (accountId, _) = await IdsAsync(phone);

        Assert.Contains("Slet din konto?", await client.GetStringAsync("/slet?konto=1", Ct));
        await client.PostFormAsync("/slet?konto=1", new Dictionary<string, string>(), Ct);
        var ok = await client.PostFormAsync("/slet/kode", new Dictionary<string, string> { ["Target"] = "konto", ["Code"] = LastCode(phone) }, Ct);
        Assert.Equal("/?besked=konto-slettet", ok.Headers.Location?.ToString());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            Assert.False(await db.Accounts.AnyAsync(a => a.Id == accountId, Ct));
            Assert.False(await db.Profiles.AnyAsync(p => p.AccountId == accountId, Ct));
            Assert.False(await db.LoginSessions.AnyAsync(s => s.AccountId == accountId, Ct));
            Assert.False(await db.LoginCodes.AnyAsync(c => c.Phone == "+45" + phone, Ct));
            Assert.False(await db.SmsMessages.AnyAsync(m => m.Phone == "+45" + phone, Ct));
            // Rækkerne bliver uden nummer, så lofterne pr. IP og pr. dag stadig tæller.
            Assert.True(await db.SmsMessages.AnyAsync(m => m.Phone == "", Ct));
        }

        Assert.Contains("Kontoen er slettet", await client.GetStringAsync("/?besked=konto-slettet", Ct));
        var after = await client.GetAsync("/min-side", Ct);
        Assert.StartsWith("https://stjaerspillet.dk/log-ind", after.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Delete_codes_and_login_codes_cannot_be_swapped_or_shared_between_accounts()
    {
        var a = NewPhone();
        await SignUpAsync(a);
        var b = NewPhone();
        await SignUpAsync(b);
        var (accountA, _) = await IdsAsync(a);
        var (accountB, _) = await IdsAsync(b);

        await using var scope = factory.Services.CreateAsyncScope();
        var login = scope.ServiceProvider.GetRequiredService<LoginService>();
        var deleteA = await login.RequestDeleteCodeAsync(accountA, true, null, Ct);
        var codeA = LastCode(a);

        // A's slettekode virker ikke for B, og ikke som login-kode.
        Assert.Equal(VerifyCodeStatus.Expired, (await login.VerifyDeleteCodeAsync(deleteA.CodeId!.Value, accountB, codeA, Ct)).Status);
        Assert.Equal(VerifyCodeStatus.Expired, (await login.VerifyCodeAsync(deleteA.CodeId!.Value, codeA, false, null, Ct)).Status);

        // En login-kode virker ikke som slettekode.
        var loginA = await login.RequestCodeAsync(a, null, Ct);
        Assert.Equal(VerifyCodeStatus.Expired, (await login.VerifyDeleteCodeAsync(loginA.CodeId!.Value, accountA, LastCode(a), Ct)).Status);

        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        Assert.True(await db.SmsMessages.AnyAsync(m => m.Phone == "+45" + a && m.Kind == SmsKind.DeleteCode, Ct));
    }

    [Fact]
    public async Task Code_page_refuses_when_a_newer_code_targets_something_else()
    {
        var phone = NewPhone();
        var client = await SignUpAsync(phone, "Emma");
        var (accountId, ids) = await IdsAsync(phone);

        // Fane 1: "Slet Emma" -> kodesiden viser Emma.
        await client.PostFormAsync($"/slet?profil={ids["Emma"]}", new Dictionary<string, string>(), Ct);
        var tab1 = await client.GetStringAsync("/slet/kode", Ct);
        var tab1Target = TargetRegex().Match(tab1).Groups[1].Value;
        Assert.Equal(ids["Emma"].ToString(), tab1Target);

        // Fane 2: "Slet min konto" overskriver den igangværende sletning.
        await client.PostFormAsync("/slet?konto=1", new Dictionary<string, string>(), Ct);
        var code = LastCode(phone);
        Assert.Contains("SLETTE hele din konto", factory.Sms.LastTo("+45" + phone)!.Text);

        // Koden indtastes på fane 1's side (Emma): intet slettes.
        var html = await client.GetStringAsync("/slet/kode", Ct);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var res = await client.PostAsync("/slet/kode", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Target"] = tab1Target,
            ["Code"] = code,
        }), Ct);
        Assert.Contains("Siden er opdateret", await res.Content.ReadAsStringAsync(Ct));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        Assert.True(await db.Accounts.AnyAsync(a => a.Id == accountId, Ct));
        Assert.True(await db.Profiles.AnyAsync(p => p.Id == ids["Emma"], Ct));
    }

    [Fact]
    public async Task Child_device_does_not_become_the_adult_when_the_child_is_deleted()
    {
        var phone = NewPhone();
        var parent = await SignUpAsync(phone, "Ida");
        var (_, ids) = await IdsAsync(phone);

        // Barnets tablet: logget ind og Ida valgt.
        var tablet = factory.CreateBrowser();
        await tablet.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        await tablet.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = LastCode(phone) }, Ct);
        await tablet.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = ids["Ida"].ToString() }, Ct);

        // Den voksne sletter Ida fra sin egen telefon.
        await parent.PostFormAsync($"/slet?profil={ids["Ida"]}", new Dictionary<string, string>(), Ct);
        await parent.PostFormAsync("/slet/kode", new Dictionary<string, string> { ["Target"] = ids["Ida"].ToString(), ["Code"] = LastCode(phone) }, Ct);

        var me = await tablet.GetStringAsync("/api/v1/mig", Ct);
        Assert.Contains("\"player\":null", me);
        Assert.DoesNotContain("Martin", me);
    }

    [GeneratedRegex("name=\"Target\" value=\"([^\"]+)\"")]
    private static partial Regex TargetRegex();

    [Fact]
    public async Task Child_profile_cannot_open_adult_pages_or_switch_to_adult_without_the_adult_check()
    {
        var phone = NewPhone();
        var client = await SignUpAsync(phone, "Ida");
        var (_, ids) = await IdsAsync(phone);
        await client.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = ids["Ida"].ToString() }, Ct);

        foreach (var path in new[] { "/min-side", $"/profil/ret/{ids["Ida"]}", "/profil/barn", "/slet?konto=1" })
        {
            var res = await client.GetAsync(path, Ct);
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.StartsWith("/profil/vaelg?tilbage=", res.Headers.Location!.ToString());
        }

        // Barnet vælger sig selv igen: til forsiden, ikke tilbage til Min side.
        var self = await client.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = ids["Ida"].ToString(), ["tilbage"] = "/min-side" }, Ct);
        Assert.Equal("/", self.Headers.Location!.ToString());
        Assert.DoesNotContain("Tilføj et barn", await client.GetStringAsync("/profil/vaelg?tilbage=%2Fmin-side", Ct));

        // Skift til den voksne kræver voksen-spørgsmålet.
        var pick = await client.PostFormAsync("/profil/vaelg", new Dictionary<string, string> { ["profileId"] = ids["Martin"].ToString(), ["tilbage"] = "/min-side" }, Ct);
        Assert.StartsWith("/profil/voksen", pick.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/min-side", Ct)).StatusCode);

        var html = await client.GetStringAsync("/profil/voksen?tilbage=%2Fmin-side", Ct);
        var numbers = Regex.Matches(Regex.Match(html, "Hvad er ([0-9]+) gange ([0-9]+)").Value, "[0-9]+").Select(m => int.Parse(m.Value)).ToArray();
        var token = Regex.Match(html, "name=\"token\" value=\"([^\"]+)\"").Groups[1].Value;

        var wrong = await client.PostFormAsync("/profil/voksen", new Dictionary<string, string> { ["token"] = token, ["answer"] = "1" }, Ct);
        Assert.Equal(HttpStatusCode.OK, wrong.StatusCode);
        Assert.Contains("Forkert svar", await wrong.Content.ReadAsStringAsync(Ct));

        var right = await client.PostFormAsync("/profil/voksen?tilbage=%2Fmin-side",
            new Dictionary<string, string> { ["token"] = token, ["answer"] = (numbers[0] * numbers[1]).ToString(), ["tilbage"] = "/min-side" }, Ct);
        Assert.Equal("/min-side", right.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/min-side", Ct)).StatusCode);
    }

    [Fact]
    public async Task Log_out_everywhere_ends_all_sessions()
    {
        var phone = NewPhone();
        var first = await SignUpAsync(phone);
        var second = factory.CreateBrowser();
        await second.PostFormAsync("/log-ind", new Dictionary<string, string> { ["Phone"] = phone }, Ct);
        await second.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = LastCode(phone) }, Ct);
        Assert.Equal(HttpStatusCode.OK, (await second.GetAsync("/min-side", Ct)).StatusCode);

        await first.PostFormAsync("/min-side", new Dictionary<string, string>(), Ct, "/log-ud?handler=Alle");
        Assert.Equal(HttpStatusCode.Redirect, (await second.GetAsync("/min-side", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await first.GetAsync("/min-side", Ct)).StatusCode);
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();
}
