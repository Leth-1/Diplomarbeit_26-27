using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Ara.Api.Einrichtung;

/// <summary>Abschnitt <c>AnfrageBegrenzung</c>: wie viele Anfragen pro Zeitfenster erlaubt sind.</summary>
public class AnfrageBegrenzungOptionen
{
    public const string Abschnitt = "AnfrageBegrenzung";

    /// <summary>Anfragen pro IP-Adresse und Fenster an Anmelden, Registrieren und Bestätigung-senden (zusammen).</summary>
    public int KontenAnfragenProFenster { get; set; } = 10;

    public int KontenFensterSekunden { get; set; } = 60;
}

/// <summary>
/// Schutz gegen Passwort-Raten und massenhaftes Registrieren mit dem eingebauten Rate Limiter von ASP.NET Core.
/// Zu viele Anfragen: 429 als Problem Details mit Retry-After-Header.
/// </summary>
public static class AnfrageBegrenzung
{
    /// <summary>Name der Richtlinie für die Konto-Endpunkte: <c>[EnableRateLimiting(AnfrageBegrenzung.Konten)]</c>.</summary>
    public const string Konten = "konten";

    public static IServiceCollection AddAraAnfrageBegrenzung(this IServiceCollection services)
    {
        services.AddOptions<AnfrageBegrenzungOptionen>().BindConfiguration(AnfrageBegrenzungOptionen.Abschnitt);

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = SchreibeProblemAsync;

            // Festes Zeitfenster pro IP-Adresse. Hinter einem Reverse-Proxy muss vorher ForwardedHeaders
            // die echte Adresse setzen, sonst teilen sich alle Clients ein Kontingent.
            o.AddPolicy(Konten, http =>
            {
                var einstellungen = http.RequestServices.GetRequiredService<IOptions<AnfrageBegrenzungOptionen>>().Value;
                return RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "unbekannt",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = einstellungen.KontenAnfragenProFenster,
                        Window = TimeSpan.FromSeconds(einstellungen.KontenFensterSekunden),
                        QueueLimit = 0,
                    });
            });
        });

        return services;
    }

    private static async ValueTask SchreibeProblemAsync(OnRejectedContext kontext, CancellationToken ct)
    {
        var http = kontext.HttpContext;
        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        var detail = "Zu viele Versuche. Bitte warte kurz und versuche es dann noch einmal.";
        if (kontext.Lease.TryGetMetadata(MetadataName.RetryAfter, out var warten))
        {
            var sekunden = (int)Math.Ceiling(warten.TotalSeconds);
            http.Response.Headers.RetryAfter = sekunden.ToString(CultureInfo.InvariantCulture);
            detail = $"Zu viele Versuche. Bitte versuche es in {sekunden} Sekunden noch einmal.";
        }

        await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Zu viele Anfragen",
                Detail = detail,
            },
        });
    }
}
