using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Login;

namespace Stjaerspil.Portal.Application.Login;

public enum RequestCodeStatus { Sent, InvalidPhone, TooManyRequests, SendFailed }

public sealed record RequestCodeResult(RequestCodeStatus Status, Guid? CodeId = null);

public enum VerifyCodeStatus { Ok, Wrong, Expired, TooManyAttempts, Blocked }

public sealed record VerifyCodeResult(
    VerifyCodeStatus Status,
    int RemainingAttempts = 0,
    Guid? AccountId = null,
    Guid? SessionId = null,
    bool IsAdmin = false,
    bool HasOwnProfile = false);

/// <summary>SMS-login: send pinkode og bekræft den. Svarer ens, uanset om nummeret har en konto.</summary>
public sealed partial class LoginService(
    IPortalDbContext db,
    ISmsGateway sms,
    IOptions<LoginOptions> options,
    IOptions<SmsOptions> smsOptions,
    TimeProvider clock,
    ILogger<LoginService> logger)
{
    /// <summary>Lås, der gør optælling og afsendelse til én operation, så parallelle forespørgsler ikke kan snyde lofterne.</summary>
    private const long SmsLockKey = 0x5374_6A53_4D53; // "StjSMS"

    private LoginOptions Options => options.Value;

    public bool IsAdmin(PhoneNumber phone) => Options.IsAdminPhone(phone.Value);

    public async Task<RequestCodeResult> RequestCodeAsync(string? phoneInput, string? ipKey, CancellationToken ct)
    {
        if (!PhoneNumber.TryParse(phoneInput, out var phone))
            return new(RequestCodeStatus.InvalidPhone);
        return await SendCodeAsync(phone, LoginPurpose.Login, ipKey, ct);
    }

    /// <summary>Kode til at bekræfte sletning af en profil eller hele kontoen. Sendes til kontoens eget nummer.</summary>
    public async Task<RequestCodeResult> RequestDeleteCodeAsync(Guid accountId, bool wholeAccount, string? ipKey, CancellationToken ct)
    {
        var phoneValue = await db.Accounts.Where(a => a.Id == accountId).Select(a => a.Phone).FirstOrDefaultAsync(ct);
        if (phoneValue is null || !PhoneNumber.TryParse(phoneValue, out var phone))
            return new(RequestCodeStatus.InvalidPhone);
        return await SendCodeAsync(phone, LoginPurpose.DeleteAccount, ipKey, ct,
            code => ComposeDeleteText(code, wholeAccount ? "hele din konto" : "en spiller"));
    }

    private async Task<RequestCodeResult> SendCodeAsync(
        PhoneNumber phone, LoginPurpose purpose, string? ipKey, CancellationToken ct, Func<string, string>? compose = null)
    {
        compose ??= ComposeText;
        var kind = purpose == LoginPurpose.Login ? SmsKind.LoginCode : SmsKind.DeleteCode;

        // 1) Under lås: tjek lofter og gem kode + SMS-log (status Pending). Kort transaktion uden netværkskald.
        var strategy = db.Database.CreateExecutionStrategy();
        var prepared = await strategy.ExecuteAsync(async () =>
        {
            LoginCode? loginCode = null;
            SmsMessage? message = null;
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({SmsLockKey})", ct);

                var now = clock.GetUtcNow();
                if (await IsRateLimitedAsync(phone, ipKey, now, ct))
                    return null;

                message = new SmsMessage(phone.Value, kind, ipKey, now);
                var blocked = await db.Accounts.AnyAsync(a => a.Phone == phone.Value && a.IsBlocked, ct);
                var skipReason = blocked ? "spærret konto"
                    : Options.SmsOnlyToAdmins && !IsAdmin(phone) ? "kun admin-numre"
                    : null;

                // Uden SMS gemmes en kode, som ikke kan gættes; svaret er det samme som ellers.
                var code = LoginCode.Generate(Options.CodeLength);
                loginCode = skipReason is null
                    ? new LoginCode(phone.Value, purpose, code, Options.CodeLifetime, ipKey, now)
                    : LoginCode.Decoy(phone.Value, purpose, Options.CodeLifetime, ipKey, now);
                if (skipReason is not null) message.MarkSkipped(skipReason);

                db.SmsMessages.Add(message);
                db.LoginCodes.Add(loginCode);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return new Prepared(loginCode.Id, message, skipReason is null ? code : null);
            }
            catch
            {
                // Ved genforsøg må de samme rækker ikke indsættes to gange.
                if (message is not null) db.SmsMessages.Entry(message).State = EntityState.Detached;
                if (loginCode is not null) db.LoginCodes.Entry(loginCode).State = EntityState.Detached;
                throw;
            }
        });

        if (prepared is null)
        {
            LogRateLimited(phone.Masked);
            return new(RequestCodeStatus.TooManyRequests);
        }

        if (prepared.Code is null)
            return new(RequestCodeStatus.Sent, prepared.CodeId);

        // 2) Send uden for transaktion og lås, så en langsom udbyder ikke holder andre hen.
        var status = RequestCodeStatus.Sent;
        try
        {
            await sms.SendAsync(phone, compose(prepared.Code), prepared.Message.Id.ToString("N"), Options.CodeLifetime, ct);
            prepared.Message.MarkSent(sms.Name);
            LogSent(phone.Masked, sms.Name);
        }
        catch (SmsSendException ex)
        {
            prepared.Message.MarkFailed(sms.Name, ex.Message);
            LogSendFailed(phone.Masked, ex.Message);
            status = RequestCodeStatus.SendFailed;
        }
        await db.SaveChangesAsync(ct);

        return status == RequestCodeStatus.Sent ? new(status, prepared.CodeId) : new(status);
    }

    private sealed record Prepared(Guid CodeId, SmsMessage Message, string? Code);

    public async Task<VerifyCodeResult> VerifyCodeAsync(
        Guid codeId, string? code, bool wantsUpdates, string? userAgent, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var (check, phoneValue) = await ClaimCodeAsync(codeId, LoginPurpose.Login, code, now, ct);
        if (check.Status != VerifyCodeStatus.Ok)
            return check;

        var phone = PhoneNumber.Parse(phoneValue!);
        var account = await GetOrCreateAccountAsync(phone, wantsUpdates, now, ct);
        if (account.IsBlocked)
            return new(VerifyCodeStatus.Blocked);

        var isAdmin = IsAdmin(phone);
        account.RecordLogin(now, isAdmin);
        var session = new LoginSession(account.Id, Options.SessionLifetime, userAgent, now);
        db.LoginSessions.Add(session);
        await db.SaveChangesAsync(ct);
        LogLoggedIn(phone.Masked);

        return new(VerifyCodeStatus.Ok, 0, account.Id, session.Id, isAdmin, account.OwnProfile is not null);
    }

    /// <summary>Bekræfter en slette-kode. Koden skal være sendt til netop denne kontos nummer.</summary>
    public async Task<VerifyCodeResult> VerifyDeleteCodeAsync(Guid codeId, Guid accountId, string? code, CancellationToken ct)
    {
        var phone = await db.Accounts.Where(a => a.Id == accountId).Select(a => a.Phone).FirstOrDefaultAsync(ct);
        var owned = phone is not null && await db.LoginCodes.AnyAsync(c => c.Id == codeId && c.Phone == phone, ct);
        if (!owned)
            return new(VerifyCodeStatus.Expired);

        var (check, _) = await ClaimCodeAsync(codeId, LoginPurpose.DeleteAccount, code, clock.GetUtcNow(), ct);
        return check.Status == VerifyCodeStatus.Ok ? new(VerifyCodeStatus.Ok, 0, accountId) : check;
    }

    /// <summary>Fælles tjek: rigtig kode, ikke udløbet, ikke for mange forsøg, og brug den præcis én gang (atomart).</summary>
    private async Task<(VerifyCodeResult Result, string? Phone)> ClaimCodeAsync(
        Guid codeId, LoginPurpose purpose, string? code, DateTimeOffset now, CancellationToken ct)
    {
        var max = Options.MaxAttempts;
        var loginCode = await db.LoginCodes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == codeId && c.Purpose == purpose, ct);
        if (loginCode is null)
            return (new(VerifyCodeStatus.Expired), null);

        var state = loginCode.StateAt(now, max);
        if (state != CodeCheck.Ok)
            return (Rejected(state), null);

        if (!loginCode.Matches(code))
        {
            // Atomar optælling: parallelle gæt kan ikke komme forbi loftet.
            var counted = await db.LoginCodes
                .Where(c => c.Id == codeId && c.UsedAt == null && c.FailedAttempts < max)
                .ExecuteUpdateAsync(u => u.SetProperty(c => c.FailedAttempts, c => c.FailedAttempts + 1), ct);
            if (counted == 0)
                return (new(VerifyCodeStatus.TooManyAttempts), null);

            var failed = await db.LoginCodes.Where(c => c.Id == codeId).Select(c => c.FailedAttempts).FirstAsync(ct);
            return (failed >= max ? new(VerifyCodeStatus.TooManyAttempts) : new(VerifyCodeStatus.Wrong, max - failed), null);
        }

        // Atomar engangsbrug: kun én forespørgsel kan bruge koden.
        var claimed = await db.LoginCodes
            .Where(c => c.Id == codeId && c.UsedAt == null && c.FailedAttempts < max && c.ExpiresAt > now)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.UsedAt, now), ct);
        return claimed == 0 ? (new(VerifyCodeStatus.Expired), null) : (new(VerifyCodeStatus.Ok), loginCode.Phone);
    }

    private async Task<Account> GetOrCreateAccountAsync(PhoneNumber phone, bool wantsUpdates, DateTimeOffset now, CancellationToken ct)
    {
        var account = await db.Accounts.Include(a => a.Profiles).FirstOrDefaultAsync(a => a.Phone == phone.Value, ct);
        if (account is not null)
        {
            if (wantsUpdates) account.SetWantsUpdates(true);
            return account;
        }

        account = new Account(phone, now);
        account.SetWantsUpdates(wantsUpdates);
        db.Accounts.Add(account);
        try
        {
            await db.SaveChangesAsync(ct);
            return account;
        }
        catch (DbUpdateException)
        {
            // Samtidig første login fra to enheder: den anden finder kontoen, som den første oprettede.
            db.Accounts.Entry(account).State = EntityState.Detached;
            return await db.Accounts.Include(a => a.Profiles).FirstAsync(a => a.Phone == phone.Value, ct);
        }
    }

    private static VerifyCodeResult Rejected(CodeCheck state) => state switch
    {
        CodeCheck.TooManyAttempts => new(VerifyCodeStatus.TooManyAttempts),
        _ => new(VerifyCodeStatus.Expired),
    };

    internal string ComposeText(string code) =>
        $"Din kode til Stjær Spillet er {code}\n\n@{smsOptions.Value.AutofillDomain} #{code}";

    internal string ComposeDeleteText(string code, string what) =>
        $"Din kode til at SLETTE {what} på Stjær Spillet er {code}. Har du ikke bedt om det, så ignorer beskeden.\n\n@{smsOptions.Value.AutofillDomain} #{code}";

    private async Task<bool> IsRateLimitedAsync(PhoneNumber phone, string? ipKey, DateTimeOffset now, CancellationToken ct)
    {
        var codeKinds = new[] { SmsKind.LoginCode, SmsKind.DeleteCode };
        var hourAgo = now.AddHours(-1);
        var dayAgo = now.AddDays(-1);

        var perPhone = await db.SmsMessages.CountAsync(
            m => m.Phone == phone.Value && m.CreatedAt > hourAgo && codeKinds.Contains(m.Kind), ct);
        if (perPhone >= Options.MaxSmsPerPhonePerHour) return true;

        // Døgnloft pr. nummer (kun sendte login-koder), så ingen kan "SMS-bombe" et nummer fra mange IP'er.
        // Admin-numre er undtaget, så en fremmed ikke kan låse admin ude.
        var isAdmin = IsAdmin(phone);
        if (!isAdmin)
        {
            var perPhoneDay = await db.SmsMessages.CountAsync(m => m.Phone == phone.Value && m.CreatedAt > dayAgo
                && m.Kind == SmsKind.LoginCode && (m.Status == SmsStatus.Sent || m.Status == SmsStatus.Pending), ct);
            if (perPhoneDay >= Options.MaxSmsPerPhonePerDay) return true;
        }

        // Forkerte koder tælles pr. nummer OG IP, så en fremmed ikke kan låse ejeren ude ved at gætte forkert.
        var failedToday = await db.LoginCodes
            .Where(c => c.Phone == phone.Value && c.CreatedAt > dayAgo && c.IpAddress == ipKey)
            .SumAsync(c => c.FailedAttempts, ct);
        if (failedToday >= Options.MaxFailedAttemptsPerPhonePerDay) return true;

        // Og et løsere loft på tværs af IP'er mod gætteri fra mange adresser.
        var failedAllIps = await db.LoginCodes
            .Where(c => c.Phone == phone.Value && c.CreatedAt > dayAgo)
            .SumAsync(c => c.FailedAttempts, ct);
        if (failedAllIps >= Options.MaxFailedAttemptsPerPhonePerDayAllIps) return true;

        if (ipKey is not null)
        {
            var perIp = await db.SmsMessages.CountAsync(
                m => m.IpAddress == ipKey && m.CreatedAt > dayAgo && codeKinds.Contains(m.Kind), ct);
            if (perIp >= Options.MaxSmsPerIpPerDay) return true;
        }

        // Admin-numre er undtaget det samlede loft, så admin altid kan logge ind, også hvis nogen har brugt kvoten op.
        if (isAdmin) return false;
        var total = await db.SmsMessages.CountAsync(
            m => m.CreatedAt > dayAgo && (m.Status == SmsStatus.Sent || m.Status == SmsStatus.Pending), ct);
        return total >= Options.MaxSmsPerDay;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Kode-SMS sendt til {Phone} via {Provider}")]
    private partial void LogSent(string phone, string provider);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Kode-SMS til {Phone} afvist af loft")]
    private partial void LogRateLimited(string phone);

    [LoggerMessage(Level = LogLevel.Error, Message = "Kode-SMS til {Phone} kunne ikke sendes: {Reason}")]
    private partial void LogSendFailed(string phone, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Logget ind: {Phone}")]
    private partial void LogLoggedIn(string phone);
}
