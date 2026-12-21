using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Ara.Core.Benachrichtigungen;

namespace Ara.Api.Tests.Infrastruktur;

/// <summary>Kurze Wege für Tests rund ums Konto: registrieren, Link aus der E-Mail holen, bestätigen.</summary>
public static partial class KontoHelfer
{
    public const string GutesPasswort = "Sicheres-Passwort-1";

    /// <summary>Eine Adresse, die in keinem anderen Test vorkommt.</summary>
    public static string NeueAdresse(string name = "test") => $"{name}-{Guid.NewGuid():N}@uni.at";

    public static Task<HttpResponseMessage> RegistrierenAsync(this HttpClient client, string email,
        string passwort = GutesPasswort, string vorname = "Anna", string nachname = "Muster") =>
        client.PostAsJsonAsync("/api/v1/konten/registrieren", new { vorname, nachname, email, passwort });

    public static Task<HttpResponseMessage> EmailBestaetigenAsync(this HttpClient client, Guid benutzerId, string token) =>
        client.PostAsJsonAsync("/api/v1/konten/email-bestaetigen", new { benutzerId, token });

    public static Task<HttpResponseMessage> AnmeldenAsync(this HttpClient client, string email, string passwort = GutesPasswort) =>
        client.PostAsJsonAsync("/api/v1/konten/anmelden", new { email, passwort });

    /// <summary>Liest BenutzerId und Token aus dem Bestätigungslink in der E-Mail.</summary>
    public static (Guid BenutzerId, string Token) BestaetigungsLink(EmailNachricht nachricht)
    {
        var treffer = LinkMuster().Match(nachricht.Text);
        Assert.True(treffer.Success, $"Kein Bestätigungslink in der E-Mail:\n{nachricht.Text}");
        return (Guid.Parse(treffer.Groups["id"].Value), Uri.UnescapeDataString(treffer.Groups["token"].Value));
    }

    /// <summary>Registriert ein Konto und bestätigt es über den Link aus der E-Mail.</summary>
    public static async Task<Guid> RegistriereUndBestaetigeAsync(this HttpClient client, FakeEmailVersand emails,
        string email, string passwort = GutesPasswort)
    {
        Assert.Equal(HttpStatusCode.Accepted, (await client.RegistrierenAsync(email, passwort)).StatusCode);
        var (id, token) = BestaetigungsLink(emails.An(email).Last());
        Assert.Equal(HttpStatusCode.NoContent, (await client.EmailBestaetigenAsync(id, token)).StatusCode);
        return id;
    }

    [GeneratedRegex(@"http://localhost:5173/email-bestaetigen\?benutzerId=(?<id>[0-9a-fA-F-]{36})&token=(?<token>[^\s""<]+)")]
    private static partial Regex LinkMuster();
}
