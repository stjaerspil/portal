using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Stjaerspil.Portal.Web.Developer;

public enum DeveloperStart { Started, WrongCode, Paused }

/// <summary>
/// Developer mode: med en firecifret kode kan en voksen se og åbne spil under udvikling på bykortet (games#295).
/// Koden er et værn mod børn, ikke en hemmelighed, der beskytter spillene: deres adresser er åbne for alle.
/// Fanen får en billet, som serveren har låst med de samme nøgler som login-cookien (de ligger i databasen). Tidspunktet for den seneste
/// aktivitet står i billetten, så timen regnes på serveren, og en genstart eller udgivelse ikke slår developer mode fra.
/// Kun forsøgene og de billetter, der er slået fra, ligger i hukommelsen.
/// </summary>
public sealed class DeveloperMode
{
    /// <summary>Så længe må der gå uden aktivitet.</summary>
    public static readonly TimeSpan IdleLimit = TimeSpan.FromHours(1);
    /// <summary>Fire cifre er hurtige at gætte: efter så mange forkerte fra samme IP er der pause.</summary>
    public const int MaxWrongPerIp = 5;
    public static readonly TimeSpan Pause = TimeSpan.FromMinutes(15);
    /// <summary>Loft for alle tilsammen, så man ikke kan gætte videre fra mange adresser.</summary>
    public const int MaxWrongPerDay = 100;

    private readonly TimeProvider _clock;
    private readonly ILogger _logger;
    private readonly byte[]? _code;
    private readonly Lock _lock = new();
    private readonly IDataProtector _tickets;
    private readonly Dictionary<Guid, DateTimeOffset> _ended = [];
    private readonly Dictionary<string, (int Wrong, DateTimeOffset Last)> _attempts = [];
    private (int Wrong, DateTimeOffset Since) _day;

    public DeveloperMode(IOptions<DeveloperModeOptions> options, TimeProvider clock, IDataProtectionProvider dp, ILogger<DeveloperMode> logger)
    {
        (_clock, _logger, _tickets) = (clock, logger, dp.CreateProtector("stj.developer.v1"));
        var code = options.Value.Code;
        if (code is { Length: 4 } && code.All(char.IsAsciiDigit)) _code = Encoding.ASCII.GetBytes(code);
        else if (!string.IsNullOrEmpty(code)) logger.LogWarning("DeveloperMode__Code er ikke fire cifre, så developer mode findes ikke");
    }

    /// <summary>Er der sat en kode? Ellers findes hverken knappen eller API'et.</summary>
    public bool IsEnabled => _code is not null;

    /// <param name="ipKey">Hvem der prøver (IpKey). Huskes kun i hukommelsen, til pausen er slut.</param>
    public DeveloperStart Start(string ipKey, string? code, out string? key)
    {
        key = null;
        if (_code is null) return DeveloperStart.WrongCode;
        var now = _clock.GetUtcNow();
        lock (_lock)
        {
            foreach (var old in _attempts.Where(a => now - a.Value.Last >= Pause).Select(a => a.Key).ToList()) _attempts.Remove(old);
            if (now - _day.Since >= TimeSpan.FromDays(1)) _day = (0, now);
            var wrong = _attempts.GetValueOrDefault(ipKey).Wrong;
            // I pausen svares der ens på en rigtig og en forkert kode, så den ikke kan gættes imens.
            if (wrong >= MaxWrongPerIp || _day.Wrong >= MaxWrongPerDay) return DeveloperStart.Paused;

            if (!CryptographicOperations.FixedTimeEquals(_code, Encoding.UTF8.GetBytes(code ?? "")))
            {
                _attempts[ipKey] = (wrong + 1, now);
                _day.Wrong++;
                if (_day.Wrong == MaxWrongPerDay) _logger.LogWarning("Developer mode er lukket for alle resten af døgnet efter {Wrong} forkerte koder", MaxWrongPerDay);
                return wrong + 1 >= MaxWrongPerIp ? DeveloperStart.Paused : DeveloperStart.WrongCode;
            }

            _attempts.Remove(ipKey);
            key = Ticket(Guid.NewGuid(), now);
            return DeveloperStart.Started;
        }
    }

    /// <summary>
    /// Der er aktivitet i fanen. Giver en ny billet, hvor timen er begyndt forfra, eller null, hvis billetten er falsk, slået fra, lavet med
    /// en anden kode, eller der er gået mere end en time; så skal koden bruges igen.
    /// </summary>
    public string? Touch(string? key)
    {
        var now = _clock.GetUtcNow();
        if (Open(key) is not { } ticket || now - ticket.Last > IdleLimit) return null;
        lock (_lock) if (_ended.ContainsKey(ticket.Id)) return null;
        return Ticket(ticket.Id, now);
    }

    /// <summary>Slår fanens billet fra, også de andre udgaver af den. Huskes kun, til de alligevel er udløbet.</summary>
    public void End(string? key)
    {
        if (Open(key) is not { } ticket) return;
        var now = _clock.GetUtcNow();
        lock (_lock)
        {
            foreach (var old in _ended.Where(e => now - e.Value > IdleLimit).Select(e => e.Key).ToList()) _ended.Remove(old);
            _ended[ticket.Id] = now;
        }
    }

    /// <summary>Koden er låst inde i billetten, så gamle billetter dør, når den skiftes.</summary>
    private string Ticket(Guid id, DateTimeOffset last) =>
        _tickets.Protect(string.Create(CultureInfo.InvariantCulture, $"{Encoding.ASCII.GetString(_code!)}|{id:N}|{last.UtcTicks}"));

    private (Guid Id, DateTimeOffset Last)? Open(string? key)
    {
        if (_code is null || string.IsNullOrEmpty(key)) return null;
        string text;
        try { text = _tickets.Unprotect(key); }
        catch (CryptographicException) { return null; }
        return text.Split('|') is [var code, var id, var last] && CryptographicOperations.FixedTimeEquals(_code, Encoding.ASCII.GetBytes(code))
            ? (Guid.ParseExact(id, "N"), new DateTimeOffset(long.Parse(last, CultureInfo.InvariantCulture), TimeSpan.Zero))
            : null;
    }
}
