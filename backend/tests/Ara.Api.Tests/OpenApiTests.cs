using System.Text.Json.Nodes;
using Ara.Api.Tests.Infrastruktur;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Ara.Api.Tests;

/// <summary>
/// Issue #23: Die OpenAPI-Beschreibung ist vollständig, und die eingecheckte Datei
/// backend/openapi/ara-v1.json passt zur laufenden API. Aus dieser Datei erzeugt das Frontend seine TypeScript-Typen.
/// </summary>
public class OpenApiTests(AraApiFactory api) : IClassFixture<AraApiFactory>
{
    private static readonly HashSet<string> HttpMethoden = ["get", "put", "post", "delete", "patch"];

    private readonly HttpClient _client = api.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
    });

    private async Task<JsonObject> LaufendesDokumentAsync()
    {
        var json = await _client.GetStringAsync("/openapi/v1.json");
        var dokument = JsonNode.Parse(json)!.AsObject();
        dokument.Remove("servers");   // hängt von der Adresse der Anfrage ab, steht nicht in der Datei
        return dokument;
    }

    private static IEnumerable<(string Pfad, string Methode, JsonObject Operation)> Operationen(JsonObject dokument) =>
        from pfad in dokument["paths"]!.AsObject()
        from op in pfad.Value!.AsObject()
        where HttpMethoden.Contains(op.Key)
        select (pfad.Key, op.Key.ToUpperInvariant(), op.Value!.AsObject());

    [Fact]
    public async Task Eingecheckte_OpenApi_Datei_ist_aktuell()
    {
        var datei = Path.Combine(BackendOrdner(), "openapi", "ara-v1.json");
        Assert.True(File.Exists(datei), $"{datei} fehlt. Einmal 'dotnet build' im Ordner backend ausführen.");

        var eingecheckt = JsonNode.Parse(await File.ReadAllTextAsync(datei))!.AsObject();
        eingecheckt.Remove("servers");
        var laufend = await LaufendesDokumentAsync();

        Assert.True(JsonNode.DeepEquals(eingecheckt, laufend),
            "backend/openapi/ara-v1.json ist veraltet. 'dotnet build' im Ordner backend ausführen und die Datei mit committen.");
    }

    [Fact]
    public async Task Jeder_Endpunkt_hat_Beschreibung_und_Erfolgsantwort()
    {
        var fehler = new List<string>();
        foreach (var (pfad, methode, op) in Operationen(await LaufendesDokumentAsync()))
        {
            if (string.IsNullOrWhiteSpace(op["summary"]?.GetValue<string>()))
                fehler.Add($"{methode} {pfad}: Beschreibung fehlt (/// <summary> am Endpunkt)");

            var antworten = op["responses"]?.AsObject() ?? [];
            if (!antworten.Any(a => a.Key.StartsWith('2')))
                fehler.Add($"{methode} {pfad}: keine Erfolgsantwort (ProducesResponseType mit 2xx)");
        }
        Assert.True(fehler.Count == 0, string.Join(Environment.NewLine, fehler));
    }

    [Fact]
    public async Task Fehlerantworten_mit_Inhalt_sind_Problem_Details()
    {
        var fehler = new List<string>();
        foreach (var (pfad, methode, op) in Operationen(await LaufendesDokumentAsync()))
        {
            foreach (var (status, antwort) in op["responses"]?.AsObject() ?? [])
            {
                if (status.StartsWith('2')) continue;
                var inhalt = antwort?["content"]?.AsObject();
                if (inhalt is null) continue;   // z. B. 401 ohne Body
                if (!inhalt.ContainsKey("application/problem+json"))
                    fehler.Add($"{methode} {pfad} {status}: Inhalt ist nicht application/problem+json");
            }
        }
        Assert.True(fehler.Count == 0, string.Join(Environment.NewLine, fehler));
    }

    [Fact]
    public async Task Antwort_401_ist_wie_beschrieben_Problem_Details()
    {
        var antwort = await _client.GetAsync("/api/v1/konten/ich");

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, antwort.StatusCode);
        Assert.Equal("application/problem+json", antwort.Content.Headers.ContentType?.MediaType);
    }

    private static string BackendOrdner()
    {
        for (var ordner = new DirectoryInfo(AppContext.BaseDirectory); ordner is not null; ordner = ordner.Parent)
        {
            if (File.Exists(Path.Combine(ordner.FullName, "Ara.sln")))
                return ordner.FullName;
        }
        throw new InvalidOperationException("Ordner backend (mit Ara.sln) nicht gefunden.");
    }
}
