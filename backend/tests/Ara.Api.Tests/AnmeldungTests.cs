using System.Net;
using System.Net.Http.Json;
using Ara.Api.Tests.Infrastruktur;
using Ara.Core.Konten;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Ara.Api.Tests;

/// <summary>Issue #21: Anmelden und Abmelden.</summary>
public class AnmeldungTests(AraApiFactory api) : IClassFixture<AraApiFactory>
{
    private record Ich(Guid Id, string Email, string Vorname, string Nachname, List<string> Rollen);

    /// <summary>Jeder Test bekommt einen eigenen Client, damit sich die Cookies nicht vermischen.</summary>
    private HttpClient NeuerClient() => api.CreateClient(new WebApplicationFactoryClientOptions
    {
        // Das Cookie ist "Secure", der Client schickt es nur über https zurück.
        BaseAddress = new Uri("https://localhost"),
    });

    [Fact]
    public async Task Anmelden_vor_der_Bestaetigung_liefert_401()
    {
        var client = NeuerClient();
        var email = KontoHelfer.NeueAdresse();
        await client.RegistrierenAsync(email);

        var antwort = await client.AnmeldenAsync(email);

        Assert.Equal(HttpStatusCode.Unauthorized, antwort.StatusCode);
        Assert.Equal("application/problem+json", antwort.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Anmelden_nach_der_Bestaetigung_liefert_200_mit_Cookie_und_ich_funktioniert()
    {
        var client = NeuerClient();
        var email = KontoHelfer.NeueAdresse();
        var id = await client.RegistriereUndBestaetigeAsync(api.Emails, email);

        var antwort = await client.AnmeldenAsync(email);

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var cookie = Assert.Single(antwort.Headers.GetValues("Set-Cookie"), c => c.StartsWith("ara.auth="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        var angemeldet = await antwort.Content.ReadFromJsonAsync<Ich>();
        Assert.Equal(id, angemeldet?.Id);

        var ich = await client.GetFromJsonAsync<Ich>("/api/v1/konten/ich");
        Assert.NotNull(ich);
        Assert.Equal(id, ich.Id);
        Assert.Equal(email, ich.Email);
        Assert.Equal([Rollen.Studierende], ich.Rollen);
    }

    [Fact]
    public async Task Falsches_Passwort_und_unbekannte_Adresse_liefern_dieselbe_Antwort_401()
    {
        var client = NeuerClient();
        var email = KontoHelfer.NeueAdresse();
        await client.RegistriereUndBestaetigeAsync(api.Emails, email);
        var unbestaetigt = KontoHelfer.NeueAdresse();
        await client.RegistrierenAsync(unbestaetigt);

        var falschesPasswort = await client.AnmeldenAsync(email, "Falsches-Passwort-1");
        var unbekannt = await client.AnmeldenAsync(KontoHelfer.NeueAdresse());
        var nichtBestaetigt = await client.AnmeldenAsync(unbestaetigt);

        var referenz = await falschesPasswort.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.Unauthorized, falschesPasswort.StatusCode);
        foreach (var antwort in new[] { unbekannt, nichtBestaetigt })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, antwort.StatusCode);
            var problem = await antwort.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal(referenz?.Title, problem?.Title);
            Assert.Equal(referenz?.Detail, problem?.Detail);
        }
        Assert.False(falschesPasswort.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Nach_5_Fehlversuchen_ist_das_Konto_gesperrt_auch_fuer_das_richtige_Passwort()
    {
        var client = NeuerClient();
        var email = KontoHelfer.NeueAdresse();
        var id = await client.RegistriereUndBestaetigeAsync(api.Emails, email);

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.AnmeldenAsync(email, "Falsches-Passwort-1")).StatusCode);

        var richtig = await client.AnmeldenAsync(email);

        Assert.Equal(HttpStatusCode.Unauthorized, richtig.StatusCode);
        using var scope = api.Services.CreateScope();
        var benutzer = scope.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
        var b = await benutzer.FindByIdAsync(id.ToString());
        Assert.True(await benutzer.IsLockedOutAsync(b!));
        Assert.InRange(b!.LockoutEnd!.Value, DateTimeOffset.UtcNow.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task Vier_Fehlversuche_sperren_noch_nicht()
    {
        var client = NeuerClient();
        var email = KontoHelfer.NeueAdresse();
        await client.RegistriereUndBestaetigeAsync(api.Emails, email);

        for (var i = 0; i < 4; i++)
            await client.AnmeldenAsync(email, "Falsches-Passwort-1");

        Assert.Equal(HttpStatusCode.OK, (await client.AnmeldenAsync(email)).StatusCode);
    }

    [Fact]
    public async Task Abmelden_liefert_204_und_danach_ist_ich_401()
    {
        var client = NeuerClient();
        var email = KontoHelfer.NeueAdresse();
        await client.RegistriereUndBestaetigeAsync(api.Emails, email);
        await client.AnmeldenAsync(email);

        var antwort = await client.PostAsync("/api/v1/konten/abmelden", null);

        Assert.Equal(HttpStatusCode.NoContent, antwort.StatusCode);
        Assert.Contains(antwort.Headers.GetValues("Set-Cookie"), c => c.StartsWith("ara.auth=;"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/konten/ich")).StatusCode);
    }

    [Fact]
    public async Task Abmelden_ohne_Anmeldung_liefert_401()
    {
        var antwort = await NeuerClient().PostAsync("/api/v1/konten/abmelden", null);

        Assert.Equal(HttpStatusCode.Unauthorized, antwort.StatusCode);
    }

    [Fact]
    public async Task Anmelden_ohne_Passwort_liefert_400_mit_Feldfehler()
    {
        var antwort = await NeuerClient().PostAsJsonAsync("/api/v1/konten/anmelden", new { email = "anna@uni.at" });

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        var problem = await antwort.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Passwort", problem!.Errors.Keys);
    }
}
