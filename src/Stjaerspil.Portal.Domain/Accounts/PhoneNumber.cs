namespace Stjaerspil.Portal.Domain.Accounts;

/// <summary>Dansk mobilnummer i formatet +45XXXXXXXX. Kun danske numre er tilladt.</summary>
public readonly record struct PhoneNumber
{
    public string Value { get; }

    private PhoneNumber(string value) => Value = value;

    /// <summary>Accepterer fx "41 00 00 09", "+45 41000009", "0045-41000009".</summary>
    public static bool TryParse(string? input, out PhoneNumber phone)
    {
        phone = default;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var trimmed = input.Trim();
        var plus = trimmed.StartsWith('+');
        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        if (trimmed.Any(c => !(char.IsAsciiDigit(c) || c is ' ' or '-' or '+' or '(' or ')' or '.'))) return false;

        if (plus || digits.StartsWith("00"))
        {
            digits = digits.StartsWith("00") ? digits[2..] : digits;
            if (!digits.StartsWith("45")) return false;
            digits = digits[2..];
        }
        else if (digits.Length == 10 && digits.StartsWith("45"))
        {
            digits = digits[2..];
        }

        // Danske numre har 8 cifre og starter ikke med 0 eller 1.
        if (digits.Length != 8 || digits[0] is '0' or '1') return false;

        phone = new PhoneNumber("+45" + digits);
        return true;
    }

    public static PhoneNumber Parse(string input) =>
        TryParse(input, out var p) ? p : throw new FormatException("Ugyldigt dansk mobilnummer.");

    /// <summary>Til logs: viser kun de sidste to cifre.</summary>
    public string Masked => $"+45 ******{Value[^2..]}";

    /// <summary>Uden plus, som Inmobile vil have det: 45XXXXXXXX.</summary>
    public string Msisdn => Value[1..];

    public override string ToString() => Masked;
}
