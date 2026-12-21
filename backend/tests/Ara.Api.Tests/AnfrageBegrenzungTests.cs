using System.Net;
using System.Net.Http.Json;
using Ara.Api.Tests.Infrastruktur;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Ara.Api.Tests;

/// <summary>API mit kleinem Limit, damit der 429-Fall schnell erreicht ist.</summary>
public class StrengeBegrenzungFactory : AraApiFactory
{
    public const int Limit = 3;
    protected override int KontenAnfragenProFenster => Limit;
}

/// <summary>Issue #21: Rate Limiting für die Konto-Endpunkte.</summary>
public class AnfrageBegrenzungTests(StrengeBegrenzungFactory api) : IClassFixture<StrengeBegrenzungFactory>
{
    private readonly HttpClient _client = api.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
    });

    [Fact]
    public async Task Zu_viele_Anfragen_liefern_429_als_Problem_Details_mit_Retry_After()
    {
        // Alle drei Endpunkte teilen sich das Kontingent pro IP-Adresse.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.AnmeldenAsync("anna@uni.at", "Falsch-123456")).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await _client.RegistrierenAsync(KontoHelfer.NeueAdresse())).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted,
            (await _client.PostAsJsonAsync("/api/v1/konten/bestaetigung-senden", new { email = "anna@uni.at" })).StatusCode);

        var antwort = await _client.AnmeldenAsync("anna@uni.at", "Falsch-123456");

        Assert.Equal(HttpStatusCode.TooManyRequests, antwort.StatusCode);
        Assert.Equal("application/problem+json", antwort.Content.Headers.ContentType?.MediaType);
        Assert.True(antwort.Headers.RetryAfter?.Delta > TimeSpan.Zero, "Retry-After fehlt");
        var problem = await antwort.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(429, problem?.Status);

        // Andere Endpunkte sind nicht begrenzt.
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/v1/status")).StatusCode);
    }
}
