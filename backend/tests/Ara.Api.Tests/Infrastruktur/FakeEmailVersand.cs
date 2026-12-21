using System.Collections.Concurrent;
using Ara.Core.Benachrichtigungen;

namespace Ara.Api.Tests.Infrastruktur;

/// <summary>
/// Ersetzt in den Tests den echten SMTP-Versand. Schickt nichts ab, sondern merkt sich jede Nachricht,
/// damit Tests z. B. den Bestätigungslink aus der E-Mail lesen können.
/// </summary>
public class FakeEmailVersand : IEmailVersand
{
    private readonly ConcurrentQueue<EmailNachricht> _nachrichten = new();

    public IReadOnlyList<EmailNachricht> Nachrichten => _nachrichten.ToArray();

    /// <summary>Alle Nachrichten an diese Adresse, älteste zuerst.</summary>
    public IReadOnlyList<EmailNachricht> An(string email) =>
        _nachrichten.Where(n => string.Equals(n.An, email, StringComparison.OrdinalIgnoreCase)).ToArray();

    public Task SendenAsync(EmailNachricht nachricht, CancellationToken ct = default)
    {
        _nachrichten.Enqueue(nachricht);
        return Task.CompletedTask;
    }
}
