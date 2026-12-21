using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Ara.Api.Konten;

/// <summary>
/// Baut die Links auf Seiten des Frontends, die in E-Mails verschickt werden.
/// Tokens von Identity enthalten Zeichen wie '+' und '/', deshalb werden sie Base64Url-kodiert.
/// </summary>
public class KontoLinks(IOptions<FrontendOptionen> optionen)
{
    /// <summary>Frontend-Seite <c>/email-bestaetigen?benutzerId=..&amp;token=..</c>, die <c>POST /api/v1/konten/email-bestaetigen</c> aufruft.</summary>
    public string EmailBestaetigen(Guid benutzerId, string token) =>
        $"{Basis()}/email-bestaetigen?benutzerId={benutzerId}&token={Uri.EscapeDataString(KodiereToken(token))}";

    public string PasswortVergessen() => $"{Basis()}/passwort-vergessen";

    /// <summary>Macht aus einem Identity-Token eine Zeichenkette, die in einer URL nicht verändert wird.</summary>
    public static string KodiereToken(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    /// <summary>Gegenstück zu <see cref="KodiereToken"/>. Liefert null, wenn die Zeichenkette kein gültiges Base64Url ist.</summary>
    public static string? DekodiereToken(string kodiert)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(kodiert));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private string Basis()
    {
        var basis = optionen.Value.BasisUrl;
        if (string.IsNullOrWhiteSpace(basis))
            throw new InvalidOperationException("Frontend:BasisUrl fehlt in der Konfiguration.");
        return basis.TrimEnd('/');
    }
}
