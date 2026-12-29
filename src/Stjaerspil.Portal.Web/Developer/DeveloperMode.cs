using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Stjaerspil.Portal.Web.Developer;

public enum DeveloperStart { Started, WrongCode, Paused }

/// <summary>
/// Developer mode: med en firecifret kode kan en voksen se og åbne spil under udvikling på bykortet (games#295).
/// Koden er et værn mod børn, ikke en hemmelighed, der beskytter spillene: deres adresser er åbne for alle.
/// Alt ligger i hukommelsen, så en genstart slår developer mode fra. Fanen får en tilfældig nøgle, og serveren holder selv øje med timen.
/// </summary>
public sealed class DeveloperMode(IOptions<DeveloperModeOptions> options, TimeProvider clock, ILogger<DeveloperMode> logger)
{
    /// <summary>Så længe må der gå uden aktivitet.</summary>
    public static readonly TimeSpan IdleLimit = TimeSpan.FromHours(1);
    /// <summary>Fire cifre er hurtige at gætte: efter så mange forkerte fra samme IP er der pause.</summary>
    public const int MaxWrongPerIp = 5;
    public static readonly TimeSpan Pause = TimeSpan.FromMinutes(15);
    /// <summary>Loft for alle tilsammen, så man ikke kan gætte videre fra mange adresser.</summary>
    public const int MaxWrongPerDay = 100;
    private const int MaxSessions = 100;

    private readonly byte[]? _code = options.Value.Code is { Length: 4 } code && code.All(char.IsAsciiDigit) ? Encoding.ASCII.GetBytes(code) : null;
    private readonly Lock _lock = new();
    private readonly Dictionary<string, DateTimeOffset> _sessions = [];
    private readonly Dictionary<string, (int Wrong, DateTimeOffset Last)> _attempts = [];
    private (int Wrong, DateTimeOffset Since) _day;

    /// <summary>Er der sat en kode? Ellers findes hverken knappen eller API'et.</summary>
    public bool IsEnabled => _code is not null;

    /// <param name="ipKey">Hvem der prøver (IpKey). Huskes kun i hukommelsen, til pausen er slut.</param>
    public DeveloperStart Start(string ipKey, string? code, out string? key)
    {
        key = null;
        if (_code is null) return DeveloperStart.WrongCode;
        var now = clock.GetUtcNow();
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
                if (_day.Wrong == MaxWrongPerDay) logger.LogWarning("Developer mode er lukket for alle resten af døgnet efter {Wrong} forkerte koder", MaxWrongPerDay);
                return wrong + 1 >= MaxWrongPerIp ? DeveloperStart.Paused : DeveloperStart.WrongCode;
            }

            _attempts.Remove(ipKey);
            foreach (var old in _sessions.Where(s => now - s.Value > IdleLimit).Select(s => s.Key).ToList()) _sessions.Remove(old);
            if (_sessions.Count >= MaxSessions) _sessions.Remove(_sessions.MinBy(s => s.Value).Key);
            key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            _sessions[key] = now;
            return DeveloperStart.Started;
        }
    }

    /// <summary>Der er aktivitet i fanen. Falsk, hvis nøglen er ukendt, eller der er gået mere end en time; så skal koden bruges igen.</summary>
    public bool Touch(string? key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        var now = clock.GetUtcNow();
        lock (_lock)
        {
            if (!_sessions.TryGetValue(key, out var last)) return false;
            if (now - last > IdleLimit)
            {
                _sessions.Remove(key);
                return false;
            }
            _sessions[key] = now;
            return true;
        }
    }

    public void End(string? key)
    {
        if (string.IsNullOrEmpty(key)) return;
        lock (_lock) _sessions.Remove(key);
    }
}
