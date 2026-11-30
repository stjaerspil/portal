using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Options;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Infrastructure.Sms;

public sealed class InmobileOptions
{
    public const string SectionName = "Inmobile";

    /// <summary>Sættes kun som env Inmobile__ApiKey i Coolify.</summary>
    public string ApiKey { get; set; } = "";

    public Uri BaseUrl { get; set; } = new("https://api.inmobile.com/");
}

/// <summary>
/// Inmobile API v4: POST /v4/sms/outgoing med Basic auth (vilkårligt brugernavn, API-nøgle som kodeord).
/// </summary>
public sealed class InmobileSmsGateway(HttpClient http, IOptions<InmobileOptions> options, IOptions<SmsOptions> sms) : ISmsGateway
{
    public string Name => "Inmobile";

    public async Task SendAsync(PhoneNumber to, string text, string reference, TimeSpan validity, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.ApiKey))
            throw new SmsSendException("Inmobile__ApiKey mangler.");

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(options.Value.BaseUrl, "v4/sms/outgoing"))
        {
            Content = JsonContent.Create(new
            {
                messages = new[]
                {
                    new
                    {
                        to = to.Msisdn,
                        countryHint = "45",
                        from = sms.Value.Sender,
                        text,
                        encoding = "auto",
                        validityPeriodInSeconds = (int)Math.Clamp(validity.TotalSeconds, 60, 172800),
                        messageId = reference,
                    },
                },
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"api:{options.Value.ApiKey}")));

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new SmsSendException("Kunne ikke kontakte Inmobile.", ex);
        }

        using (response)
        {
            // Svarets indhold logges ikke, da det kan indeholde mobilnummeret.
            if (!response.IsSuccessStatusCode)
                throw new SmsSendException($"Inmobile svarede {(int)response.StatusCode}.");
        }
    }
}
