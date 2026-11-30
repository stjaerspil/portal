using System.Collections.Concurrent;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Infrastructure.Sms;

public sealed record FakeSms(string To, string Text, DateTimeOffset SentAt);

/// <summary>Sender intet. Gemmer de seneste beskeder i hukommelsen til tests og lokal udvikling.</summary>
public sealed class FakeSmsGateway(TimeProvider clock) : ISmsGateway
{
    private readonly ConcurrentQueue<FakeSms> _messages = new();

    public string Name => "Fake";

    /// <summary>Sæt til true i tests for at simulere en fejl hos udbyderen.</summary>
    public bool FailNext { get; set; }

    public IReadOnlyList<FakeSms> Messages => [.. _messages];

    public Task SendAsync(PhoneNumber to, string text, string reference, TimeSpan validity, CancellationToken cancellationToken)
    {
        if (FailNext)
        {
            FailNext = false;
            throw new SmsSendException("Simuleret fejl");
        }

        _messages.Enqueue(new FakeSms(to.Value, text, clock.GetUtcNow()));
        while (_messages.Count > 200 && _messages.TryDequeue(out _)) { }
        return Task.CompletedTask;
    }

    public FakeSms? LastTo(string phone) => Messages.LastOrDefault(m => m.To == phone);

    public void Clear() => _messages.Clear();
}
