using System.Security.Cryptography;

namespace Stjaerspil.Portal.Domain.Login;

/// <summary>
/// En engangs-pinkode sendt på SMS. Kun et HMAC af koden gemmes. Udløber og låses efter for mange forsøg.
/// </summary>
public sealed class LoginCode
{
    private LoginCode() { }

    public LoginCode(string phone, LoginPurpose purpose, string code, TimeSpan lifetime, string? ipAddress, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        Phone = phone;
        Purpose = purpose;
        Salt = RandomNumberGenerator.GetBytes(16);
        CodeHash = Hash(Salt, code);
        CreatedAt = now;
        ExpiresAt = now + lifetime;
        IpAddress = ipAddress;
    }

    public Guid Id { get; private set; }
    public string Phone { get; private set; } = "";
    public LoginPurpose Purpose { get; private set; }
    public byte[] Salt { get; private set; } = [];
    public byte[] CodeHash { get; private set; } = [];
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public int FailedAttempts { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public string? IpAddress { get; private set; }

    public static string Generate(int length)
    {
        var max = (int)Math.Pow(10, length);
        return RandomNumberGenerator.GetInt32(0, max).ToString($"D{length}");
    }

    /// <summary>
    /// En kode, som ikke kan gættes (fx når der ikke sendes SMS). Svaret udadtil er det samme som for en rigtig kode.
    /// </summary>
    public static LoginCode Decoy(string phone, LoginPurpose purpose, TimeSpan lifetime, string? ipAddress, DateTimeOffset now) =>
        new(phone, purpose, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), lifetime, ipAddress, now);

    /// <summary>Kodens tilstand uden at se på den indtastede kode.</summary>
    public CodeCheck StateAt(DateTimeOffset now, int maxAttempts) =>
        UsedAt is not null ? CodeCheck.Used
        : now >= ExpiresAt ? CodeCheck.Expired
        : FailedAttempts >= maxAttempts ? CodeCheck.TooManyAttempts
        : CodeCheck.Ok;

    /// <summary>Sammenligner i konstant tid. Ændrer intet; tællere opdateres atomart i databasen.</summary>
    public bool Matches(string? code)
    {
        var candidate = new string((code ?? "").Where(char.IsAsciiDigit).ToArray());
        return CryptographicOperations.FixedTimeEquals(Hash(Salt, candidate), CodeHash);
    }

    /// <summary>Enkelttrådet udgave af tjekket (bruges i domænetests). Login bruger atomare opdateringer i stedet.</summary>
    public CodeCheck Check(string? code, int maxAttempts, DateTimeOffset now)
    {
        var state = StateAt(now, maxAttempts);
        if (state != CodeCheck.Ok) return state;

        if (Matches(code))
        {
            UsedAt = now;
            return CodeCheck.Ok;
        }

        FailedAttempts++;
        return FailedAttempts >= maxAttempts ? CodeCheck.TooManyAttempts : CodeCheck.Wrong;
    }

    public int RemainingAttempts(int maxAttempts) => Math.Max(0, maxAttempts - FailedAttempts);

    private static byte[] Hash(byte[] salt, string code) => HMACSHA256.HashData(salt, System.Text.Encoding.UTF8.GetBytes(code));
}

public enum LoginPurpose
{
    Login = 0,
    DeleteAccount = 1,
}

public enum CodeCheck
{
    Ok,
    Wrong,
    Expired,
    TooManyAttempts,
    Used,
}
