using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Parallelle forespørgsler må ikke kunne snyde lofterne for gæt og SMS'er.</summary>
public partial class ConcurrencyTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<T> InScope<T>(Func<LoginService, Task<T>> action)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<LoginService>());
    }

    [Fact]
    public async Task Parallel_wrong_guesses_cannot_exceed_five_attempts()
    {
        const string phone = "50000001";
        var requested = await InScope(l => l.RequestCodeAsync(phone, null, Ct));
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
        var wrong = code == "000000" ? "111111" : "000000";

        var results = await Task.WhenAll(Enumerable.Range(0, 40).Select(_ =>
            InScope(l => l.VerifyCodeAsync(requested.CodeId!.Value, wrong, false, null, Ct))));

        Assert.True(results.Count(r => r.Status == VerifyCodeStatus.Wrong) <= 4);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        Assert.Equal(5, (await db.LoginCodes.SingleAsync(c => c.Id == requested.CodeId, Ct)).FailedAttempts);

        // Selv den rigtige kode virker ikke længere.
        var after = await InScope(l => l.VerifyCodeAsync(requested.CodeId!.Value, code, false, null, Ct));
        Assert.Equal(VerifyCodeStatus.TooManyAttempts, after.Status);
    }

    [Fact]
    public async Task Parallel_correct_submissions_log_in_only_once()
    {
        const string phone = "50000002";
        var requested = await InScope(l => l.RequestCodeAsync(phone, null, Ct));
        var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            InScope(l => l.VerifyCodeAsync(requested.CodeId!.Value, code, false, null, Ct))));

        Assert.Single(results, r => r.Status == VerifyCodeStatus.Ok);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        Assert.Equal(1, await db.Accounts.CountAsync(a => a.Phone == "+45" + phone, Ct));
    }

    [Fact]
    public async Task Parallel_code_requests_send_at_most_three_sms()
    {
        const string phone = "50000003";
        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            InScope(l => l.RequestCodeAsync(phone, null, Ct))));

        Assert.Equal(3, results.Count(r => r.Status == RequestCodeStatus.Sent));
        Assert.Equal(3, factory.Sms.Messages.Count(m => m.To == "+45" + phone));
    }

    [Fact]
    public async Task Ten_wrong_guesses_per_day_block_new_codes_for_that_number()
    {
        const string phone = "50000004";
        for (var round = 0; round < 2; round++)
        {
            var requested = await InScope(l => l.RequestCodeAsync(phone, null, Ct));
            Assert.Equal(RequestCodeStatus.Sent, requested.Status);
            var code = CodeRegex().Match(factory.Sms.LastTo("+45" + phone)!.Text).Value;
            var wrong = code == "000000" ? "111111" : "000000";
            for (var i = 0; i < 5; i++)
                await InScope(l => l.VerifyCodeAsync(requested.CodeId!.Value, wrong, false, null, Ct));
        }

        var third = await InScope(l => l.RequestCodeAsync(phone, null, Ct));
        Assert.Equal(RequestCodeStatus.TooManyRequests, third.Status);
    }

    [GeneratedRegex("[0-9]{6}")]
    private static partial Regex CodeRegex();
}
