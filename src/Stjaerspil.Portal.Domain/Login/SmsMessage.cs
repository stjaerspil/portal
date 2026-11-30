namespace Stjaerspil.Portal.Domain.Login;

/// <summary>Log over sendte SMS'er. Bruges til rate limits og admin-oversigt over forbrug. Indeholder aldrig koden.</summary>
public sealed class SmsMessage
{
    private SmsMessage() { }

    public SmsMessage(string phone, SmsKind kind, string? ipAddress, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        Phone = phone;
        Kind = kind;
        IpAddress = ipAddress;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }
    public string Phone { get; private set; } = "";
    public SmsKind Kind { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public SmsStatus Status { get; private set; } = SmsStatus.Pending;
    public string? Provider { get; private set; }
    public string? Error { get; private set; }

    public void MarkSent(string provider) { Status = SmsStatus.Sent; Provider = provider; }

    public void MarkSkipped(string reason) { Status = SmsStatus.Skipped; Error = reason; }

    public void MarkFailed(string provider, string error)
    {
        Status = SmsStatus.Failed;
        Provider = provider;
        Error = error.Length > 500 ? error[..500] : error;
    }
}

public enum SmsKind
{
    LoginCode = 0,
    DeleteCode = 1,
    AdminNotice = 2,
}

public enum SmsStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2,
    /// <summary>Ikke sendt, fx fordi kun admin-numre må få SMS endnu.</summary>
    Skipped = 3,
}
