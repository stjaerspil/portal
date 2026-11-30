using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Login;

namespace Stjaerspil.Portal.Application.Content;

/// <summary>
/// SMS til admin, når der er indhold der venter. Højst én pr. <see cref="ContentOptions.AdminNoticeInterval"/>,
/// og den tæller med i det samlede SMS-loft pr. døgn.
/// </summary>
public sealed partial class AdminNoticeService(
    IPortalDbContext db, ISmsGateway sms, IOptions<LoginOptions> login, IOptions<ContentOptions> content,
    TimeProvider clock, ILogger<AdminNoticeService> logger)
{
    private const long NoticeLockKey = 0x5374_6A41_444D; // "StjADM"

    public async Task NotifyPendingAsync(CancellationToken ct)
    {
        var admins = new List<PhoneNumber>();
        foreach (var raw in login.Value.AdminPhones)
            if (PhoneNumber.TryParse(raw, out var n) && admins.All(a => a.Value != n.Value)) admins.Add(n);
        if (admins.Count == 0) return;

        var strategy = db.Database.CreateExecutionStrategy();
        var prepared = await strategy.ExecuteAsync(async () =>
        {
            var messages = new List<(PhoneNumber Phone, SmsMessage Message)>();
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({NoticeLockKey})", ct);
                var now = clock.GetUtcNow();
                var since = now - content.Value.AdminNoticeInterval;
                if (await db.SmsMessages.AnyAsync(m => m.Kind == SmsKind.AdminNotice && m.CreatedAt > since, ct))
                    return null;
                var dayAgo = now.AddDays(-1);
                var today = await db.SmsMessages.CountAsync(
                    m => m.CreatedAt > dayAgo && (m.Status == SmsStatus.Sent || m.Status == SmsStatus.Pending), ct);
                if (today + admins.Count > login.Value.MaxSmsPerDay)
                    return null;

                foreach (var admin in admins)
                {
                    var message = new SmsMessage(admin.Value, SmsKind.AdminNotice, null, now);
                    db.SmsMessages.Add(message);
                    messages.Add((admin, message));
                }
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return messages;
            }
            catch
            {
                foreach (var (_, m) in messages) db.SmsMessages.Entry(m).State = EntityState.Detached;
                throw;
            }
        });
        if (prepared is null) return;

        var pending = await db.ContentItems.CountAsync(c => c.Status == ContentStatus.Pending, ct);
        var text = pending == 1
            ? $"Stjær Spillet: 1 ting venter på godkendelse. {content.Value.AdminUrl}"
            : $"Stjær Spillet: {pending} ting venter på godkendelse. {content.Value.AdminUrl}";
        foreach (var (phone, message) in prepared)
        {
            try
            {
                await sms.SendAsync(phone, text, message.Id.ToString("N"), TimeSpan.FromHours(12), ct);
                message.MarkSent(sms.Name);
                LogSent(phone.Masked);
            }
            catch (SmsSendException ex)
            {
                message.MarkFailed(sms.Name, ex.Message);
                LogFailed(phone.Masked, ex.Message);
            }
        }
        await db.SaveChangesAsync(ct);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Admin-SMS om ventende indhold sendt til {Phone}")]
    private partial void LogSent(string phone);

    [LoggerMessage(Level = LogLevel.Error, Message = "Admin-SMS til {Phone} kunne ikke sendes: {Reason}")]
    private partial void LogFailed(string phone, string reason);
}
