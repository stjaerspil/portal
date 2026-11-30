using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Stjaerspil.Portal.Infrastructure.Persistence;

/// <summary>
/// Kører EF Core migrations ved opstart, før appen tager imod trafik.
/// Venter op til ca. 2 minutter på databasen (fx når server og database genstarter samtidig).
/// Npgsql tager en lås under migrering, så to containere under en udrulning er sikre.
/// </summary>
internal sealed partial class DatabaseMigrator(IServiceProvider services, ILogger<DatabaseMigrator> logger) : IHostedService
{
    private const int MaxAttempts = 12;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await MigrateAsync(cancellationToken);
                return;
            }
            catch (Exception ex) when (attempt < MaxAttempts && IsTransient(ex))
            {
                var delay = TimeSpan.FromSeconds(Math.Min(2 * attempt, 15));
                LogWaiting(attempt, MaxAttempts, delay.TotalSeconds, ex.Message);
                await Task.Delay(delay, cancellationToken);
            }
        }
    }

    private async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
        {
            LogApplying(pending.Count);
            await db.Database.MigrateAsync(cancellationToken);
        }
    }

    private static bool IsTransient(Exception ex) => ex switch
    {
        NpgsqlException { IsTransient: true } => true,
        System.Net.Sockets.SocketException => true,
        TimeoutException => true,
        _ when ex.InnerException is not null => IsTransient(ex.InnerException),
        _ => false,
    };

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Anvender {Count} database-migration(er)")]
    private partial void LogApplying(int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database ikke klar (forsøg {Attempt}/{Max}), prøver igen om {Seconds}s: {Reason}")]
    private partial void LogWaiting(int attempt, int max, double seconds, string reason);
}
