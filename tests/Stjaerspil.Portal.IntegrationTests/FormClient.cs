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

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();
}
