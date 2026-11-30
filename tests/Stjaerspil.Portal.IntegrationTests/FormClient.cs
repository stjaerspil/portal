using System.Text.RegularExpressions;

namespace Stjaerspil.Portal.IntegrationTests;

/// <summary>Hjælper til at udfylde Razor Pages-formularer med antiforgery-token, som en browser gør.</summary>
public static partial class FormClient
{
    public static async Task<HttpResponseMessage> PostFormAsync(
        this HttpClient client, string getUrl, IDictionary<string, string> fields, CancellationToken ct, string? postUrl = null)
    {
        var html = await client.GetStringAsync(getUrl, ct);
        var token = TokenRegex().Match(html);
        if (!token.Success) throw new InvalidOperationException($"Ingen antiforgery-token på {getUrl}");

        var form = new Dictionary<string, string>(fields) { ["__RequestVerificationToken"] = token.Groups[1].Value };
        return await client.PostAsync(postUrl ?? getUrl, new FormUrlEncodedContent(form), ct);
    }

    /// <summary>Svarer rigtigt på voksen-spørgsmålet, som når en voksen skifter fra et barn til sig selv.</summary>
    public static async Task<HttpResponseMessage> PassAdultCheckAsync(this HttpClient client, CancellationToken ct)
    {
        var html = await client.GetStringAsync("/profil/voksen", ct);
        var q = Regex.Match(html, "Hvad er ([0-9]+) gange ([0-9]+)");
        var token = Regex.Match(html, "name=\"token\" value=\"([^\"]+)\"").Groups[1].Value;
        var answer = (int.Parse(q.Groups[1].Value) * int.Parse(q.Groups[2].Value)).ToString();
        return await client.PostFormAsync("/profil/voksen", new Dictionary<string, string> { ["token"] = token, ["answer"] = answer }, ct);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();
}
