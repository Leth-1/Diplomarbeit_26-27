namespace Ara.Core.Benachrichtigungen;

/// <summary>
/// Verschickt E-Mails. Die Umsetzung (SMTP mit MailKit) liegt in Ara.Infrastructure,
/// in den Tests wird sie durch eine Attrappe ersetzt, die Nachrichten nur mitschreibt.
/// </summary>
public interface IEmailVersand
{
    /// <summary>Schickt die Nachricht ab. Wirft eine Ausnahme, wenn der Mailserver sie nicht annimmt.</summary>
    Task SendenAsync(EmailNachricht nachricht, CancellationToken ct = default);
}
