using System.Net;
using System.Text;
using Ara.Api.Einrichtung;
using Ara.Api.Tests.Infrastruktur;
using Ara.Core.Konten;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Ara.Api.Tests;

/// <summary>Wer darf einen Endpunkt aufrufen.</summary>
public enum Zugriff { Oeffentlich, Angemeldet, NurStudierende, NurPersonal }

/// <summary>
/// Issue #22, Abnahmekriterium A06: Jeder Endpunkt hat eine festgelegte Rolle.
/// Ohne Anmeldung 401, mit falscher Rolle 403. (Fremde Datensätze mit 404 prüfen die Tests der jeweiligen Endpunkte.)
/// </summary>
public class BerechtigungenTests(AraApiFactory api) : IClassFixture<AraApiFactory>
{
    /// <summary>
    /// Die Soll-Liste. Jeder neue Endpunkt kommt hier hinein, sonst schlägt
    /// <see cref="Jeder_Endpunkt_hat_eine_festgelegte_Regel"/> fehl.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, Zugriff> Regeln = new Dictionary<string, Zugriff>
    {
        ["GET api/v1/status"] = Zugriff.Oeffentlich,
        ["POST api/v1/konten/registrieren"] = Zugriff.Oeffentlich,
        ["POST api/v1/konten/email-bestaetigen"] = Zugriff.Oeffentlich,
        ["POST api/v1/konten/bestaetigung-senden"] = Zugriff.Oeffentlich,
        ["POST api/v1/konten/anmelden"] = Zugriff.Oeffentlich,
        ["GET api/v1/konten/ich"] = Zugriff.Angemeldet,
        ["POST api/v1/konten/abmelden"] = Zugriff.Angemeldet,
    };

    private HttpClient NeuerClient() => api.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost"),
    });

    [Fact]
    public void Jeder_Endpunkt_hat_eine_festgelegte_Regel()
    {
        var ist = IstRegeln(api.Services);
        var fehler = new List<string>();

        foreach (var (endpunkt, zugriff) in ist)
        {
            if (!Regeln.TryGetValue(endpunkt, out var soll))
                fehler.Add($"{endpunkt}: fehlt in BerechtigungenTests.Regeln (ist: {zugriff})");
            else if (soll != zugriff)
                fehler.Add($"{endpunkt}: soll {soll}, ist {zugriff}");
        }
        foreach (var endpunkt in Regeln.Keys.Except(ist.Keys))
            fehler.Add($"{endpunkt}: steht in Regeln, gibt es aber nicht (mehr)");

        Assert.True(fehler.Count == 0, string.Join(Environment.NewLine, fehler));
    }

    [Fact]
    public async Task Ohne_Anmeldung_liefert_jeder_geschuetzte_Endpunkt_401()
    {
        var client = NeuerClient();
        var fehler = new List<string>();

        foreach (var (endpunkt, _) in Regeln.Where(r => r.Value != Zugriff.Oeffentlich))
        {
            var antwort = await client.SendAsync(Anfrage(endpunkt));
            if (antwort.StatusCode != HttpStatusCode.Unauthorized)
                fehler.Add($"{endpunkt}: {(int)antwort.StatusCode} statt 401");
        }
        Assert.True(fehler.Count == 0, string.Join(Environment.NewLine, fehler));
    }

    [Fact]
    public async Task Mit_falscher_Rolle_liefert_jeder_Rollen_Endpunkt_403()
    {
        var alsStudierende = await RollenHelfer.AngemeldeterClientAsync(api, NeuerClient(), Rollen.Studierende);
        var alsPersonal = await RollenHelfer.AngemeldeterClientAsync(api, NeuerClient(), Rollen.Personal);
        var fehler = new List<string>();

        foreach (var (endpunkt, zugriff) in Regeln)
        {
            var falsch = zugriff switch
            {
                Zugriff.NurPersonal => alsStudierende,
                Zugriff.NurStudierende => alsPersonal,
                _ => null,
            };
            if (falsch is null) continue;

            var antwort = await falsch.SendAsync(Anfrage(endpunkt));
            if (antwort.StatusCode != HttpStatusCode.Forbidden)
                fehler.Add($"{endpunkt}: {(int)antwort.StatusCode} statt 403");
        }
        Assert.True(fehler.Count == 0, string.Join(Environment.NewLine, fehler));
    }

    /// <summary>Ist-Regeln aus den echten Endpunkten der laufenden App (Attribute und RequireAuthorization).</summary>
    public static Dictionary<string, Zugriff> IstRegeln(IServiceProvider services)
    {
        var ergebnis = new Dictionary<string, Zugriff>();
        var endpunkte = services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null);
        foreach (var e in endpunkte)
        {
            var methoden = e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"];
            foreach (var methode in methoden)
                ergebnis[$"{methode} {e.RoutePattern.RawText}"] = ZugriffVon(e.Metadata);
        }
        return ergebnis;
    }

    private static Zugriff ZugriffVon(EndpointMetadataCollection metadaten)
    {
        if (metadaten.GetMetadata<IAllowAnonymous>() is not null) return Zugriff.Oeffentlich;
        var regeln = metadaten.GetOrderedMetadata<IAuthorizeData>();
        if (regeln.Count == 0) return Zugriff.Oeffentlich;   // weder Anmeldung noch Rolle verlangt
        if (regeln.Any(r => r.Policy == Berechtigungen.NurPersonal || (r.Roles?.Contains(Rollen.Personal) ?? false)))
            return Zugriff.NurPersonal;
        if (regeln.Any(r => r.Policy == Berechtigungen.NurStudierende || (r.Roles?.Contains(Rollen.Studierende) ?? false)))
            return Zugriff.NurStudierende;
        return Zugriff.Angemeldet;   // [Authorize] ohne Rolle oder nur RequireAuthorization() aus Program.cs
    }

    /// <summary>Baut eine Anfrage aus "METHODE pfad/{parameter}"; Parameter werden mit einer zufälligen Guid gefüllt.</summary>
    public static HttpRequestMessage Anfrage(string endpunkt)
    {
        var (methode, vorlage) = (endpunkt.Split(' ')[0], endpunkt.Split(' ')[1]);
        var pfad = "/" + string.Join('/', vorlage.Split('/').Select(t => t.StartsWith('{') ? Guid.NewGuid().ToString() : t));
        var anfrage = new HttpRequestMessage(new HttpMethod(methode), pfad);
        if (methode is "POST" or "PUT" or "PATCH")
            anfrage.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        return anfrage;
    }
}

/// <summary>
/// Beweist mit Test-Endpunkten, dass Rollen-Richtlinien und die Standard-Anmeldepflicht greifen,
/// auch solange es noch keine echten Endpunkte nur für eine Rolle gibt.
/// </summary>
public class RollenpruefungTests(RollenTestFactory api) : IClassFixture<RollenTestFactory>
{
    private HttpClient NeuerClient() => api.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost"),
    });

    [Theory]
    [InlineData("nur-personal")]
    [InlineData("nur-studierende")]
    [InlineData("ohne-attribut")]
    public async Task Ohne_Anmeldung_401(string pfad)
    {
        var antwort = await NeuerClient().GetAsync($"/api/v1/test-rollen/{pfad}");
        Assert.Equal(HttpStatusCode.Unauthorized, antwort.StatusCode);
    }

    [Theory]
    [InlineData(Rollen.Studierende, "nur-personal", HttpStatusCode.Forbidden)]
    [InlineData(Rollen.Studierende, "nur-studierende", HttpStatusCode.OK)]
    [InlineData(Rollen.Studierende, "ohne-attribut", HttpStatusCode.OK)]
    [InlineData(Rollen.Personal, "nur-personal", HttpStatusCode.OK)]
    [InlineData(Rollen.Personal, "nur-studierende", HttpStatusCode.Forbidden)]
    [InlineData(Rollen.Personal, "ohne-attribut", HttpStatusCode.OK)]
    public async Task Rolle_bestimmt_den_Zugriff(string rolle, string pfad, HttpStatusCode erwartet)
    {
        var client = await RollenHelfer.AngemeldeterClientAsync(api, NeuerClient(), rolle);
        var antwort = await client.GetAsync($"/api/v1/test-rollen/{pfad}");
        Assert.Equal(erwartet, antwort.StatusCode);
    }
}

public static class RollenHelfer
{
    /// <summary>Legt ein bestätigtes Konto mit genau dieser Rolle an und meldet den Client damit an.</summary>
    public static async Task<HttpClient> AngemeldeterClientAsync(AraApiFactory api, HttpClient client, string rolle)
    {
        var email = KontoHelfer.NeueAdresse(rolle.ToLowerInvariant());
        var id = await client.RegistriereUndBestaetigeAsync(api.Emails, email);

        if (rolle != Rollen.Studierende)
        {
            using var scope = api.Services.CreateScope();
            var benutzer = scope.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
            var b = await benutzer.FindByIdAsync(id.ToString());
            Assert.NotNull(b);
            Assert.True((await benutzer.RemoveFromRoleAsync(b, Rollen.Studierende)).Succeeded);
            Assert.True((await benutzer.AddToRoleAsync(b, rolle)).Succeeded);
        }

        var anmeldung = await client.AnmeldenAsync(email);
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);
        return client;
    }
}
