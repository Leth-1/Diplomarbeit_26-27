using Ara.Core.Benachrichtigungen;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Ara.Infrastructure.Email;

/// <summary>Verschickt E-Mails per SMTP mit MailKit. Pro Nachricht eine eigene Verbindung.</summary>
public class SmtpEmailVersand(IOptions<EmailOptionen> optionen, ILogger<SmtpEmailVersand> log) : IEmailVersand
{
    public async Task SendenAsync(EmailNachricht nachricht, CancellationToken ct = default)
    {
        var o = optionen.Value;
        if (string.IsNullOrWhiteSpace(o.SmtpHost))
            throw new InvalidOperationException("Email:SmtpHost fehlt in der Konfiguration.");

        var mime = ErstelleMimeNachricht(nachricht, o);

        using var client = new SmtpClient();
        await client.ConnectAsync(o.SmtpHost, o.SmtpPort,
            o.StartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, ct);

        if (!string.IsNullOrEmpty(o.Benutzername))
            await client.AuthenticateAsync(o.Benutzername, o.Passwort ?? "", ct);

        await client.SendAsync(mime, ct);
        await client.DisconnectAsync(true, ct);

        // Nur den Betreff protokollieren, die Adresse ist ein personenbezogenes Datum.
        log.LogInformation("E-Mail verschickt: {Betreff}", nachricht.Betreff);
    }

    /// <summary>Baut aus der Nachricht eine MIME-Nachricht (Text und optional HTML als Alternativen).</summary>
    public static MimeMessage ErstelleMimeNachricht(EmailNachricht nachricht, EmailOptionen o)
    {
        if (string.IsNullOrWhiteSpace(o.Absender))
            throw new InvalidOperationException("Email:Absender fehlt in der Konfiguration.");

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(o.AbsenderName, o.Absender));
        mime.To.Add(MailboxAddress.Parse(nachricht.An));
        mime.Subject = nachricht.Betreff;

        var body = new BodyBuilder { TextBody = nachricht.Text };
        if (nachricht.Html is not null) body.HtmlBody = nachricht.Html;
        mime.Body = body.ToMessageBody();

        return mime;
    }
}
