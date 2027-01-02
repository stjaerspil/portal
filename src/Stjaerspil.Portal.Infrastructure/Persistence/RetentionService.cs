using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Stjaerspil.Portal.Application.Play;

namespace Stjaerspil.Portal.Infrastructure.Persistence;

/// <summary>
/// Sletter gamle data: pinkoder efter 1 døgn, SMS-log (nummer og IP) efter 90 dage,
/// udløbne eller loggede-ud sessioner efter 30 dage, numre på logins til slettede konti, når loginet alligevel var udløbet, hilsner mellem spillere efter 14 dage, spillede runder og besøg i spillene efter et år,
/// og gårde, som andre ikke må se.
/// </summary>
internal sealed partial class RetentionService(IServiceProvider services, TimeProvider clock, ILogger<RetentionService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), clock, stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogFailed(ex);
            }
            await Task.Delay(TimeSpan.FromHours(6), clock, stoppingToken);
        }
    }

    internal async Task CleanAsync(CancellationToken ct)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var now = clock.GetUtcNow();

        var codes = await db.LoginCodes.Where(c => c.CreatedAt < now.AddDays(-1)).ExecuteDeleteAsync(ct);
        var sms = await db.SmsMessages.Where(m => m.CreatedAt < now.AddDays(-90)).ExecuteDeleteAsync(ct);
        var sessions = await db.LoginSessions
            .Where(s => s.ExpiresAt < now.AddDays(-30) || s.RevokedAt < now.AddDays(-30))
            .ExecuteDeleteAsync(ct);
        sessions += await db.DeletedSessions.Where(s => s.ExpiresAt < now).ExecuteDeleteAsync(ct);
        var greetings = await db.Greetings
            .Where(g => g.CreatedAt < now.AddDays(-Domain.Play.Greeting.RetentionDays)).ExecuteDeleteAsync(ct);
        var rounds = await db.GameRounds
            .Where(r => r.CreatedAt < now.AddDays(-Domain.Play.GameRound.RetentionDays)).ExecuteDeleteAsync(ct);
        var visits = await db.GameVisits
            .Where(v => v.StartedAt < now.AddDays(-Domain.Play.GameVisit.RetentionDays)).ExecuteDeleteAsync(ct);
        var farms = await scope.ServiceProvider.GetRequiredService<ShowcaseService>().DeleteHiddenFarmsAsync(ct);
        if (codes + sms + sessions + greetings + rounds + visits + farms > 0) LogCleaned(codes, sms, sessions, greetings, rounds, visits, farms);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Oprydning: {Codes} koder, {Sms} SMS-logs, {Sessions} sessioner, {Greetings} hilsner, {Rounds} runder, {Visits} besøg, {Farms} skjulte gårde slettet")]
    private partial void LogCleaned(int codes, int sms, int sessions, int greetings, int rounds, int visits, int farms);

    [LoggerMessage(Level = LogLevel.Error, Message = "Oprydning fejlede")]
    private partial void LogFailed(Exception ex);
}
