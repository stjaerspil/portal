using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Domain.Login;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

public partial class LoginTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static int _next = 30000000;

    private static string NewPhone() => (Interlocked.Increment(ref _next)).ToString();

    private async Task<HttpResponseMessage> RequestCodeAsync(HttpClient client, string phone, bool wantsUpdates = false) =>
        await client.PostFormAsync("/log-ind", new Dictionary<string, string>
        {
            ["Phone"] = phone,
            ["WantsUpdates"] = wantsUpdates ? "true" : "false",
        }, Ct);

    private Task<HttpResponseMessage> SubmitCodeAsync(HttpClient client, string code) =>
        client.PostFormAsync("/log-ind/kode", new Dictionary<string, string> { ["Code"] = code }, Ct);

    private string LastCode(string phone)
    {
        var sms = factory.Sms.LastTo("+45" + phone) ?? throw new InvalidOperationException("Ingen SMS");
        return CodeRegex().Match(sms.Text).Value;
    }

    private async Task<HttpClient> LoginAsync(string phone, bool createProfile = true)
    {
        var client = factory.CreateBrowser();
        await RequestCodeAsync(client, phone);
        var response = await SubmitCodeAsync(client, LastCode(phone));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        if (createProfile && response.Headers.Location?.ToString() == "/profil/ny")
        {
            var created = await client.PostFormAsync("/profil/ny", new Dictionary<string, string>
            {
                ["FirstName"] = "Ida",
                ["Avatar"] = "unicorn",
                ["BirthYear"] = "2018",
                ["NameMayBeShown"] = "true",
            }, Ct);
            Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        }
        return client;
    }

    [Fact]
    public async Task Full_signup_flow_creates_account_profile_and_shows_it_on_front_page()
    {
        var phone = NewPhone();
        var client = factory.CreateBrowser();

        var login = await client.GetStringAsync("/log-ind", Ct);
        Assert.Contains("Bed en voksen om hjælp", login);

        var sent = await RequestCodeAsync(client, phone, wantsUpdates: true);
        Assert.Equal(HttpStatusCode.Redirect, sent.StatusCode);
        Assert.Equal("/log-ind/kode", sent.Headers.Location?.ToString());

        var codePage = await client.GetStringAsync("/log-ind/kode", Ct);
        Assert.Contains("******" + phone[^2..], codePage);
        Assert.DoesNotContain(phone, codePage);

        var verified = await SubmitCodeAsync(client, LastCode(phone));
        Assert.Equal("/profil/ny", verified.Headers.Location?.ToString());
        AssertAuthCookie(verified);

        var created = await client.PostFormAsync("/profil/ny", new Dictionary<string, string>
        {
            ["FirstName"] = "Ida",
            ["Avatar"] = "unicorn",
            ["NameMayBeShown"] = "true",
        }, Ct);
        Assert.Equal("/", created.Headers.Location?.ToString());

        var front = await client.GetStringAsync("/", Ct);
        Assert.Contains("Ida", front);
        Assert.Contains("Log ud", front);
        Assert.DoesNotContain("Log ind</a>", front);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var account = await db.Accounts.Include(a => a.Profiles).SingleAsync(a => a.Phone == "+45" + phone, Ct);
        Assert.True(account.WantsUpdates);
        Assert.Equal("unicorn", Assert.Single(account.Profiles).Avatar);
    }

    [Fact]
    public async Task Sms_contains_code_and_autofill_line()
    {
        var phone = NewPhone();
        await RequestCodeAsync(factory.CreateBrowser(), phone);
        var sms = factory.Sms.LastTo("+45" + phone)!;
        var code = LastCode(phone);

        Assert.Matches("^[0-9]{6}$", code);
        Assert.EndsWith($"@stjaerspillet.dk #{code}", sms.Text);
    }

    [Fact]
    public async Task Auth_cookie_is_httponly_secure_lax_and_lasts_six_months()
    {
        var phone = NewPhone();
        var client = factory.CreateBrowser();
        await RequestCodeAsync(client, phone);
        var verified = await SubmitCodeAsync(client, LastCode(phone));
        AssertAuthCookie(verified);
    }

    private static void AssertAuthCookie(HttpResponseMessage response)
    {
        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("stj_login="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("domain=.stjaerspillet.dk", cookie, StringComparison.OrdinalIgnoreCase);
        var expires = DateTimeOffset.Parse(ExpiresRegex().Match(cookie).Groups[1].Value);
        Assert.InRange(expires - DateTimeOffset.UtcNow, TimeSpan.FromDays(179), TimeSpan.FromDays(181));
    }

    [Fact]
    public async Task Returning_user_goes_straight_to_front_page()
    {
        var phone = NewPhone();
        await LoginAsync(phone);
        var client = factory.CreateBrowser();
        await RequestCodeAsync(client, phone);
        var verified = await SubmitCodeAsync(client, LastCode(phone));
        Assert.Equal("/", verified.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Same_response_for_new_and_existing_numbers()
    {
        var existing = NewPhone();
        await LoginAsync(existing);
        var fresh = NewPhone();

        var a = await RequestCodeAsync(factory.CreateBrowser(), existing);
        var b = await RequestCodeAsync(factory.CreateBrowser(), fresh);

        Assert.Equal(a.StatusCode, b.StatusCode);
        Assert.Equal(a.Headers.Location, b.Headers.Location);
    }

    [Fact]
    public async Task Wrong_code_shows_remaining_attempts_and_locks_after_five()
    {
        var phone = NewPhone();
        var client = factory.CreateBrowser();
        await RequestCodeAsync(client, phone);
        var correct = LastCode(phone);
        var wrong = correct == "000000" ? "111111" : "000000";

        for (var left = 4; left >= 1; left--)
        {
            var html = await (await SubmitCodeAsync(client, wrong)).Content.ReadAsStringAsync(Ct);
            Assert.Contains($"{left} forsøg tilbage", html);
        }
        var locked = await (await SubmitCodeAsync(client, wrong)).Content.ReadAsStringAsync(Ct);
        Assert.Contains("For mange forkerte forsøg", locked);

        var afterLock = await SubmitCodeAsync(client, correct);
        Assert.Equal(HttpStatusCode.OK, afterLock.StatusCode);
        Assert.False(afterLock.Headers.Contains("Set-Cookie") &&
                     afterLock.Headers.GetValues("Set-Cookie").Any(c => c.StartsWith("stj_login=")));
    }

    [Fact]
    public async Task Code_expires_after_five_minutes()
    {
        var phone = NewPhone();
        var client = factory.CreateBrowser();
        await RequestCodeAsync(client, phone);
        var code = LastCode(phone);

        factory.Clock.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));
        var html = await (await SubmitCodeAsync(client, code)).Content.ReadAsStringAsync(Ct);
        Assert.Contains("Koden er udløbet", html);
    }

    [Theory]
    [InlineData("1234")]
    [InlineData("+46 701234567")]
    [InlineData("abc")]
    public async Task Invalid_numbers_get_a_danish_error_and_no_sms(string phone)
    {
        var before = factory.Sms.Messages.Count;
        var response = await RequestCodeAsync(factory.CreateBrowser(), phone);
        var html = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("dansk mobilnummer med 8 cifre", html);
        Assert.Equal(before, factory.Sms.Messages.Count);
    }

    [Fact]
    public async Task Max_three_sms_per_number_per_hour()
    {
        var phone = NewPhone();
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Redirect, (await RequestCodeAsync(factory.CreateBrowser(), phone)).StatusCode);

        var fourth = await RequestCodeAsync(factory.CreateBrowser(), phone);
        Assert.Contains("for mange koder", await fourth.Content.ReadAsStringAsync(Ct));
        Assert.Equal(3, factory.Sms.Messages.Count(m => m.To == "+45" + phone));

        factory.Clock.Advance(TimeSpan.FromMinutes(61));
        Assert.Equal(HttpStatusCode.Redirect, (await RequestCodeAsync(factory.CreateBrowser(), phone)).StatusCode);
    }

    [Fact]
    public async Task Max_ten_sms_per_ip_per_day()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var login = scope.ServiceProvider.GetRequiredService<LoginService>();
        const string ip = "203.0.113.7";

        for (var i = 0; i < 10; i++)
            Assert.Equal(RequestCodeStatus.Sent, (await login.RequestCodeAsync(NewPhone(), ip, Ct)).Status);
        Assert.Equal(RequestCodeStatus.TooManyRequests, (await login.RequestCodeAsync(NewPhone(), ip, Ct)).Status);
        Assert.Equal(RequestCodeStatus.Sent, (await login.RequestCodeAsync(NewPhone(), "203.0.113.8", Ct)).Status);
    }

    [Fact]
    public async Task Sms_gateway_failure_is_reported_and_logged()
    {
        factory.Sms.FailNext = true;
        var phone = NewPhone();
        var response = await RequestCodeAsync(factory.CreateBrowser(), phone);
        Assert.Contains("kunne ikke sende", await response.Content.ReadAsStringAsync(Ct));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var logged = await db.SmsMessages.SingleAsync(m => m.Phone == "+45" + phone, Ct);
        Assert.Equal(SmsStatus.Failed, logged.Status);
    }

    [Fact]
    public async Task Logout_revokes_session_so_old_cookie_stops_working()
    {
        var phone = NewPhone();
        var client = await LoginAsync(phone);
        var html = await client.GetStringAsync("/", Ct);
        Assert.Contains("Log ud", html);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var logout = await client.PostAsync("/log-ud", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["__RequestVerificationToken"] = token }), Ct);
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);

        var after = await client.GetStringAsync("/", Ct);
        Assert.Contains("Log ind", after);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var account = await db.Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct);
        Assert.All(await db.LoginSessions.Where(s => s.AccountId == account.Id).ToListAsync(Ct), s => Assert.NotNull(s.RevokedAt));
    }

    [Fact]
    public async Task Revoked_session_cookie_is_rejected()
    {
        var phone = NewPhone();
        var client = factory.CreateBrowser();
        await RequestCodeAsync(client, phone);
        var verified = await SubmitCodeAsync(client, LastCode(phone));
        var authCookie = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("stj_login=")).Split(';')[0];

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            var account = await db.Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct);
            foreach (var s in await db.LoginSessions.Where(s => s.AccountId == account.Id).ToListAsync(Ct))
                s.Revoke(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(Ct);
        }

        var replay = factory.CreateBrowser();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/profil/ny");
        request.Headers.Add("Cookie", authCookie);
        var response = await replay.SendAsync(request, Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://stjaerspillet.dk/log-ind", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Blocked_account_gets_no_sms_and_cannot_log_in()
    {
        var phone = NewPhone();
        var client = await LoginAsync(phone);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
            (await db.Accounts.SingleAsync(a => a.Phone == "+45" + phone, Ct)).Block();
            await db.SaveChangesAsync(Ct);
        }

        // Eksisterende login holder op med at virke.
        Assert.Contains("Log ind", await client.GetStringAsync("/", Ct));

        // Samme svar som alle andre, men ingen SMS.
        var before = factory.Sms.Messages.Count(m => m.To == "+45" + phone);
        var response = await RequestCodeAsync(factory.CreateBrowser(), phone);
        Assert.Equal("/log-ind/kode", response.Headers.Location?.ToString());
        Assert.Equal(before, factory.Sms.Messages.Count(m => m.To == "+45" + phone));
    }

    [Fact]
    public async Task Admin_phone_gets_admin_role()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var login = scope.ServiceProvider.GetRequiredService<LoginService>();
        var requested = await login.RequestCodeAsync(PortalFactory.AdminPhone, null, Ct);
        var code = CodeRegex().Match(factory.Sms.LastTo(PortalFactory.AdminPhone)!.Text).Value;

        var result = await login.VerifyCodeAsync(requested.CodeId!.Value, code, false, null, Ct);
        Assert.Equal(VerifyCodeStatus.Ok, result.Status);
        Assert.True(result.IsAdmin);
    }

    [Fact]
    public async Task Profile_page_requires_login()
    {
        var response = await factory.CreateBrowser().GetAsync("/profil/ny", Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://stjaerspillet.dk/log-ind", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Code_page_without_pending_login_redirects_to_login()
    {
        var response = await factory.CreateBrowser().GetAsync("/log-ind/kode", Ct);
        Assert.Equal("/log-ind", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Privacy_page_renders_markdown()
    {
        var html = await factory.CreateBrowser().GetStringAsync("/privatliv", Ct);
        Assert.Contains("<h1", html);
        Assert.Contains("Privatliv på Stjær Spillet", html);
        Assert.Contains("Spillene får aldrig mobilnummeret", html);
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();

    [GeneratedRegex("expires=([^;]+)", RegexOptions.IgnoreCase)]
    private static partial Regex ExpiresRegex();
}

public class SmsOnlyToAdminsTests : IClassFixture<PortalFactory>
{
    private readonly PortalFactory _factory;

    public SmsOnlyToAdminsTests(PortalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Only_admin_numbers_get_sms_when_restricted()
    {
        var ct = TestContext.Current.CancellationToken;
        var app = _factory.WithWebHostBuilder(b => b.UseSetting("Login:SmsOnlyToAdmins", "true"));
        await using var scope = app.Services.CreateAsyncScope();
        var login = scope.ServiceProvider.GetRequiredService<LoginService>();
        var sms = app.Services.GetRequiredService<Stjaerspil.Portal.Infrastructure.Sms.FakeSmsGateway>();

        var other = await login.RequestCodeAsync("40404040", null, ct);
        var admin = await login.RequestCodeAsync(PortalFactory.AdminPhone, null, ct);

        Assert.Equal(RequestCodeStatus.Sent, other.Status); // samme svar udadtil
        Assert.Equal(RequestCodeStatus.Sent, admin.Status);
        Assert.Null(sms.LastTo("+4540404040"));
        Assert.NotNull(sms.LastTo(PortalFactory.AdminPhone));

        // Koden til nummeret uden SMS kan ikke gættes: ingen 6-cifret kode passer.
        foreach (var guess in new[] { "000000", "123456", "999999" })
        {
            var r = await login.VerifyCodeAsync(other.CodeId!.Value, guess, false, null, ct);
            Assert.NotEqual(VerifyCodeStatus.Ok, r.Status);
        }
    }
}
