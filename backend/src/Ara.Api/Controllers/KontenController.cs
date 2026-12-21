using Ara.Api.Contracts;
using Ara.Api.Konten;
using Ara.Core.Benachrichtigungen;
using Ara.Core.Konten;
using Ara.Infrastructure.Persistenz;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Ara.Api.Controllers;

/// <summary>
/// Konten (F01, F02): Registrieren, E-Mail bestätigen, eigenes Konto. Passwort-Reset folgt hier.
/// Grundsatz: Keine Antwort verrät, ob es zu einer E-Mail-Adresse ein Konto gibt.
/// </summary>
[ApiController]
[Route("api/v1/konten")]
public class KontenController(
    UserManager<Benutzer> benutzer,
    AraDbContext db,
    IEmailVersand email,
    KontoLinks links,
    TimeProvider zeit) : ControllerBase
{
    public record IchAntwort(Guid Id, string Email, string Vorname, string Nachname, IList<string> Rollen);

    private static readonly HinweisAntwort EmailUnterwegs =
        new("Wir haben dir eine E-Mail geschickt. Bitte schau in dein Postfach.");

    /// <summary>Das eigene Konto. Ohne Anmeldung: 401.</summary>
    [HttpGet("ich")]
    [Authorize]
    [ProducesResponseType<IchAntwort>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IchAntwort>> Ich()
    {
        var b = await benutzer.GetUserAsync(User);
        if (b is null) return Unauthorized();
        return new IchAntwort(b.Id, b.Email ?? "", b.Vorname, b.Nachname, await benutzer.GetRolesAsync(b));
    }

    /// <summary>
    /// Registriert ein Konto mit der Rolle Studierende und schickt einen Bestätigungslink (24 Stunden gültig).
    /// </summary>
    /// <remarks>
    /// Antwortet immer mit 202 und demselben Text, auch wenn es die Adresse schon gibt (sonst könnte man
    /// ausprobieren, wer ein Konto hat). In dem Fall wird nichts angelegt, die Person bekommt stattdessen
    /// eine E-Mail "Du hast bereits ein Konto" mit Link zu "Passwort vergessen".
    /// Ungültige Eingaben (auch ein zu schwaches Passwort) liefern 400 mit den Fehlern pro Feld.
    /// </remarks>
    [HttpPost("registrieren")]
    [AllowAnonymous]
    [ProducesResponseType<HinweisAntwort>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Registrieren(RegistrierenAnfrage anfrage, CancellationToken ct)
    {
        var adresse = anfrage.Email.Trim();
        var jetzt = zeit.GetUtcNow();
        var neu = new Benutzer
        {
            Id = Guid.CreateVersion7(jetzt),
            UserName = adresse,
            Email = adresse,
            Vorname = anfrage.Vorname.Trim(),
            Nachname = anfrage.Nachname.Trim(),
            ErstelltAm = jetzt,
        };

        // Passwortregeln zuerst prüfen, sonst würde nur eine neue Adresse mit 400 antworten und eine
        // vorhandene mit 202. Das würde verraten, welche Adressen ein Konto haben.
        foreach (var pruefer in benutzer.PasswordValidators)
        {
            var ergebnis = await pruefer.ValidateAsync(benutzer, neu, anfrage.Passwort);
            foreach (var fehler in ergebnis.Errors)
                ModelState.AddModelError(nameof(RegistrierenAnfrage.Passwort), fehler.Description);
        }
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        // CreateAsync rechnet den Passwort-Hash auch bei einer vorhandenen Adresse, bevor es sie ablehnt.
        // Damit dauern beide Fälle ungefähr gleich lang.
        await using (var transaktion = await db.Database.BeginTransactionAsync(ct))
        {
            var angelegt = await benutzer.CreateAsync(neu, anfrage.Passwort);
            if (angelegt.Succeeded)
            {
                await benutzer.AddToRoleAsync(neu, Rollen.Studierende);
                await transaktion.CommitAsync(ct);
                await SendeBestaetigungAsync(neu, ct);
                return Accepted(EmailUnterwegs);
            }

            if (!angelegt.Errors.Any(IstDoppelteAdresse))
            {
                foreach (var fehler in angelegt.Errors)
                    ModelState.AddModelError(FeldFuer(fehler), fehler.Description);
                return ValidationProblem(ModelState);
            }
        }

        var vorhanden = await benutzer.FindByEmailAsync(adresse)
            ?? throw new InvalidOperationException("Identity meldet eine doppelte Adresse, findet das Konto aber nicht.");
        string? neuerLink = await benutzer.IsEmailConfirmedAsync(vorhanden) ? null : await BestaetigungsLinkAsync(vorhanden);
        await email.SendenAsync(
            KontoEmails.BereitsRegistriert(vorhanden.Email!, vorhanden.Vorname, links.PasswortVergessen(), neuerLink), ct);
        return Accepted(EmailUnterwegs);
    }

    /// <summary>Bestätigt die E-Mail-Adresse mit den Daten aus dem Link. Danach ist die Anmeldung möglich.</summary>
    /// <remarks>
    /// Ungültiger, abgelaufener (älter als 24 Stunden) oder fremder Token: 400. Erneutes Bestätigen mit einem
    /// noch gültigen Link ist kein Fehler.
    /// </remarks>
    [HttpPost("email-bestaetigen")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> EmailBestaetigen(EmailBestaetigenAnfrage anfrage)
    {
        var token = KontoLinks.DekodiereToken(anfrage.Token);
        var b = token is null ? null : await benutzer.FindByIdAsync(anfrage.BenutzerId.ToString());

        // Unbekanntes Konto und falscher Token bekommen dieselbe Antwort.
        if (b is null || !(await benutzer.ConfirmEmailAsync(b, token!)).Succeeded)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Bestätigung fehlgeschlagen",
                detail: "Der Link ist ungültig oder abgelaufen. Du kannst einen neuen anfordern.");
        }

        return NoContent();
    }

    /// <summary>Schickt einen neuen Bestätigungslink, falls es ein noch nicht bestätigtes Konto mit dieser Adresse gibt.</summary>
    /// <remarks>Antwortet immer mit 202 und demselben Text, damit niemand herausfindet, welche Adressen ein Konto haben.</remarks>
    [HttpPost("bestaetigung-senden")]
    [AllowAnonymous]
    [ProducesResponseType<HinweisAntwort>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> BestaetigungSenden(BestaetigungSendenAnfrage anfrage, CancellationToken ct)
    {
        var b = await benutzer.FindByEmailAsync(anfrage.Email.Trim());
        if (b is not null && !await benutzer.IsEmailConfirmedAsync(b))
            await SendeBestaetigungAsync(b, ct);

        return Accepted(EmailUnterwegs);
    }

    private async Task SendeBestaetigungAsync(Benutzer b, CancellationToken ct) =>
        await email.SendenAsync(KontoEmails.Bestaetigung(b.Email!, b.Vorname, await BestaetigungsLinkAsync(b)), ct);

    private async Task<string> BestaetigungsLinkAsync(Benutzer b) =>
        links.EmailBestaetigen(b.Id, await benutzer.GenerateEmailConfirmationTokenAsync(b));

    private static bool IstDoppelteAdresse(IdentityError fehler) =>
        fehler.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName);

    /// <summary>Ordnet Fehler von Identity dem passenden Feld der Anfrage zu.</summary>
    private static string FeldFuer(IdentityError fehler) => fehler.Code switch
    {
        _ when fehler.Code.StartsWith("Password", StringComparison.Ordinal) => nameof(RegistrierenAnfrage.Passwort),
        nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName) => nameof(RegistrierenAnfrage.Email),
        _ => "",
    };
}
