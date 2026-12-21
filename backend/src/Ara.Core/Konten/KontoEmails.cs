using System.Net;
using Ara.Core.Benachrichtigungen;

namespace Ara.Core.Konten;

/// <summary>
/// Texte der E-Mails rund ums Konto. Die Links baut die API (sie kennt die Adresse des Frontends).
/// </summary>
public static class KontoEmails
{
    /// <summary>Wie lange ein Bestätigungslink gilt. Muss zur Konfiguration des Token-Providers passen.</summary>
    public static readonly TimeSpan BestaetigungGueltig = TimeSpan.FromHours(24);

    /// <summary>Nach der Registrierung oder auf Anfrage: Link zum Bestätigen der E-Mail-Adresse.</summary>
    public static EmailNachricht Bestaetigung(string an, string vorname, string bestaetigungsLink) => new(
        an,
        "ARA: Bitte bestätige deine E-Mail-Adresse",
        $"""
        Hallo {vorname},

        bitte bestätige deine E-Mail-Adresse, damit du dich bei ARA anmelden kannst:

        {bestaetigungsLink}

        Der Link gilt {BestaetigungGueltig.TotalHours:0} Stunden. Wenn du dich nicht registriert hast, kannst du diese E-Mail ignorieren.
        """,
        $"""
        <p>Hallo {Html(vorname)},</p>
        <p>bitte bestätige deine E-Mail-Adresse, damit du dich bei ARA anmelden kannst:</p>
        <p><a href="{Html(bestaetigungsLink)}">E-Mail-Adresse bestätigen</a></p>
        <p>Der Link gilt {BestaetigungGueltig.TotalHours:0} Stunden. Wenn du dich nicht registriert hast, kannst du diese E-Mail ignorieren.</p>
        """);

    /// <summary>
    /// Jemand wollte sich mit einer Adresse registrieren, zu der es schon ein Konto gibt.
    /// Die API antwortet in diesem Fall genauso wie bei einer neuen Adresse, die Information steht nur in dieser E-Mail.
    /// </summary>
    /// <param name="bestaetigungsLink">Nur gesetzt, wenn das Konto noch nicht bestätigt ist.</param>
    public static EmailNachricht BereitsRegistriert(string an, string vorname, string passwortVergessenLink, string? bestaetigungsLink)
    {
        var textBestaetigung = bestaetigungsLink is null ? "" : $"""


            Dein Konto ist noch nicht bestätigt. Hier ist ein neuer Bestätigungslink ({BestaetigungGueltig.TotalHours:0} Stunden gültig):

            {bestaetigungsLink}
            """;
        var htmlBestaetigung = bestaetigungsLink is null ? "" : $"""

            <p>Dein Konto ist noch nicht bestätigt. Hier ist ein <a href="{Html(bestaetigungsLink)}">neuer Bestätigungslink</a> ({BestaetigungGueltig.TotalHours:0} Stunden gültig).</p>
            """;

        return new EmailNachricht(
            an,
            "ARA: Du hast bereits ein Konto",
            $"""
            Hallo {vorname},

            gerade wollte sich jemand mit dieser E-Mail-Adresse bei ARA registrieren. Du hast bereits ein Konto, ein zweites ist nicht nötig.

            Passwort vergessen? Hier kannst du ein neues festlegen:

            {passwortVergessenLink}{textBestaetigung}

            Wenn du das nicht warst, kannst du diese E-Mail ignorieren.
            """,
            $"""
            <p>Hallo {Html(vorname)},</p>
            <p>gerade wollte sich jemand mit dieser E-Mail-Adresse bei ARA registrieren. Du hast bereits ein Konto, ein zweites ist nicht nötig.</p>
            <p>Passwort vergessen? <a href="{Html(passwortVergessenLink)}">Hier kannst du ein neues festlegen.</a></p>{htmlBestaetigung}
            <p>Wenn du das nicht warst, kannst du diese E-Mail ignorieren.</p>
            """);
    }

    private static string Html(string text) => WebUtility.HtmlEncode(text);
}
