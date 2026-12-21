using System.ComponentModel.DataAnnotations;

namespace Ara.Api.Contracts;

// Anfragen und Antworten von /api/v1/konten. Fehlerhafte Felder kommen als ValidationProblemDetails (400)
// mit dem Feldnamen als Schlüssel, z. B. errors.Passwort.

/// <summary>Neues Konto für Studierende.</summary>
public class RegistrierenAnfrage
{
    [Required, StringLength(100)]
    public string Vorname { get; init; } = "";

    [Required, StringLength(100)]
    public string Nachname { get; init; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = "";

    /// <summary>Mindestens 10 Zeichen mit Groß- und Kleinbuchstaben und einer Ziffer.</summary>
    [Required, StringLength(128)]
    public string Passwort { get; init; } = "";
}

/// <summary>Daten aus dem Bestätigungslink (<c>/email-bestaetigen?benutzerId=..&amp;token=..</c>).</summary>
public class EmailBestaetigenAnfrage
{
    [Required]
    public Guid BenutzerId { get; init; }

    /// <summary>Der Token genau so, wie er im Link steht (Base64Url).</summary>
    [Required]
    public string Token { get; init; } = "";
}

/// <summary>Neuen Bestätigungslink anfordern.</summary>
public class BestaetigungSendenAnfrage
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = "";
}

/// <summary>Antwort, wenn die API eine E-Mail verschickt (oder bewusst nicht verrät, ob sie eine verschickt hat).</summary>
public record HinweisAntwort(string Nachricht);

/// <summary>Anmelden mit E-Mail-Adresse und Passwort.</summary>
public class AnmeldenAnfrage
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = "";

    [Required, StringLength(128)]
    public string Passwort { get; init; } = "";
}
