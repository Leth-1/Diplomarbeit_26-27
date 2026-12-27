using Microsoft.OpenApi;

namespace Ara.Api.Einrichtung;

/// <summary>
/// OpenAPI-Beschreibung der API (Issue #23). Daraus erzeugt das Frontend seine TypeScript-Typen.
/// Die Beschreibungen der Endpunkte kommen aus den XML-Kommentaren der Controller
/// (<c>GenerateDocumentationFile</c> in Ara.Api.csproj).
/// </summary>
public static class OpenApiEinrichtung
{
    public const string Dokument = "v1";

    /// <summary>True, wenn die App nur beim Build zum Erzeugen von openapi/ara-v1.json gestartet wurde.</summary>
    public static bool LaeuftAlsDokumentGenerator =>
        System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    public static IServiceCollection AddAraOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(Dokument, o => o.AddDocumentTransformer((dokument, _, _) =>
        {
            dokument.Info = new OpenApiInfo
            {
                Title = "ARA API",
                Version = "v1",
                Description = "Raumbuchungsplattform der Ordination Kliebergasse. "
                    + "Anmeldung über das Cookie ara.auth (POST /api/v1/konten/anmelden). "
                    + "Fehler kommen als Problem Details (application/problem+json), Beträge in Cent, Zeiten in UTC.",
            };
            return Task.CompletedTask;
        }));
        return services;
    }
}
