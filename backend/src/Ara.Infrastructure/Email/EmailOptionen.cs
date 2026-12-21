namespace Ara.Infrastructure.Email;

/// <summary>
/// Einstellungen für den Mailversand, Abschnitt <c>Email</c> in appsettings.json.
/// In der Entwicklung zeigen sie auf Mailpit (localhost:1025, ohne TLS).
/// Benutzername und Passwort für den echten Server nur über user-secrets oder Umgebungsvariablen setzen.
/// </summary>
public class EmailOptionen
{
    public const string Abschnitt = "Email";

    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;

    /// <summary>true: Verbindung mit STARTTLS verschlüsseln (Pflicht für echte Mailserver). false: unverschlüsselt (nur Mailpit).</summary>
    public bool StartTls { get; set; } = true;

    public string Absender { get; set; } = "";
    public string AbsenderName { get; set; } = "ARA";

    /// <summary>Optional. Leer lassen, wenn der Server keine Anmeldung braucht (Mailpit).</summary>
    public string? Benutzername { get; set; }
    public string? Passwort { get; set; }
}
