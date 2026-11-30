using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Application.Abstractions;

/// <summary>Sender SMS. I test og lokalt bruges altid en falsk udgave, så der aldrig sendes rigtige SMS'er.</summary>
public interface ISmsGateway
{
    string Name { get; }

    /// <param name="reference">Vores egen id for beskeden (maks 50 tegn).</param>
    /// <exception cref="SmsSendException">Når beskeden ikke kunne sendes.</exception>
    Task SendAsync(PhoneNumber to, string text, string reference, TimeSpan validity, CancellationToken cancellationToken);
}

public sealed class SmsSendException(string message, Exception? inner = null) : Exception(message, inner);
