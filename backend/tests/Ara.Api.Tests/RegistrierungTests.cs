using System.Net;
using System.Net.Http.Json;
using System.Text;
using Ara.Api.Konten;
using Ara.Api.Tests.Infrastruktur;
using Ara.Core.Konten;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ara.Api.Tests;

/// <summary>Issue #20: Registrierung mit E-Mail-Bestätigung.</summary>
public class RegistrierungTests(AraApiFactory api) : IClassFixture<AraApiFactory>
{
    private readonly HttpClient _client = api.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
    });

    [Fact]
    public async Task Neue_Adresse_liefert_202_und_legt_unbestaetigtes_Konto_mit_Rolle_Studierende_an()
    {
        var email = KontoHelfer.NeueAdresse();
        var vorher = DateTimeOffset.UtcNow;

        var antwort = await _client.RegistrierenAsync(email, vorname: "Anna", nachname: "Muster");

        Assert.Equal(HttpStatusCode.Accepted, antwort.StatusCode);
        using var scope = api.Services.CreateScope();
        var benutzer = scope.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
        var b = await benutzer.FindByEmailAsync(email);
        Assert.NotNull(b);
        Assert.Equal("Anna", b.Vorname);
        Assert.Equal("Muster", b.Nachname);
        Assert.False(b.EmailConfirmed);
        Assert.InRange(b.ErstelltAm, vorher.AddSeconds(-1), DateTimeOffset.UtcNow.AddSeconds(1));
        Assert.Equal([Rollen.Studierende], await benutzer.GetRolesAsync(b));
    }

    [Fact]
    public async Task Neue_Adresse_bekommt_Bestaetigungslink_per_Email()
    {
        var email = KontoHelfer.NeueAdresse();

        await _client.RegistrierenAsync(email);

        var nachricht = Assert.Single(api.Emails.An(email));
        Assert.Contains("bestätige", nachricht.Betreff);
        var (id, token) = KontoHelfer.BestaetigungsLink(nachricht);
        Assert.NotEqual(Guid.Empty, id);
        Assert.NotEmpty(token);
    }

    [Fact]
    public async Task Vorhandene_Adresse_liefert_genau_dieselbe_Antwort_wie_eine_neue()
    {
        var email = KontoHelfer.NeueAdresse();

        var neu = await _client.RegistrierenAsync(email);
        var nochmal = await _client.RegistrierenAsync(email.ToUpperInvariant(), vorname: "Mallory");

        Assert.Equal(HttpStatusCode.Accepted, neu.StatusCode);
        Assert.Equal(neu.StatusCode, nochmal.StatusCode);
        Assert.Equal(neu.Content.Headers.ContentType, nochmal.Content.Headers.ContentType);
        Assert.Equal(await neu.Content.ReadAsStringAsync(), await nochmal.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Vorhandene_Adresse_legt_kein_zweites_Konto_an_und_schickt_Hinweis_mit_Passwort_vergessen()
    {
        var email = KontoHelfer.NeueAdresse();
        await _client.RegistriereUndBestaetigeAsync(api.Emails, email);

        await _client.RegistrierenAsync(email, vorname: "Mallory");

        using var scope = api.Services.CreateScope();
        var benutzer = scope.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
        var normalisiert = benutzer.NormalizeEmail(email);
        Assert.Single(benutzer.Users.Where(u => u.NormalizedEmail == normalisiert));
        Assert.Equal("Anna", (await benutzer.FindByEmailAsync(email))!.Vorname);

        var hinweis = api.Emails.An(email).Last();
        Assert.Equal("ARA: Du hast bereits ein Konto", hinweis.Betreff);
        Assert.Contains("http://localhost:5173/passwort-vergessen", hinweis.Text);
        Assert.DoesNotContain("email-bestaetigen", hinweis.Text);   // Konto ist schon bestätigt
    }

    [Fact]
    public async Task Vorhandenes_unbestaetigtes_Konto_bekommt_im_Hinweis_einen_neuen_gueltigen_Link()
    {
        var email = KontoHelfer.NeueAdresse();
        await _client.RegistrierenAsync(email);

        await _client.RegistrierenAsync(email);

        var hinweis = api.Emails.An(email).Last();
        Assert.Equal("ARA: Du hast bereits ein Konto", hinweis.Betreff);
        var (id, token) = KontoHelfer.BestaetigungsLink(hinweis);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.EmailBestaetigenAsync(id, token)).StatusCode);
    }

    [Fact]
    public async Task Ungueltige_Eingaben_liefern_400_mit_Fehlern_pro_Feld()
    {
        var antwort = await _client.PostAsJsonAsync("/api/v1/konten/registrieren",
            new { vorname = "", nachname = "Muster", email = "keine-adresse", passwort = KontoHelfer.GutesPasswort });

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        Assert.Equal("application/problem+json", antwort.Content.Headers.ContentType?.MediaType);
        var problem = await antwort.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("Vorname", problem.Errors.Keys);
        Assert.Contains("Email", problem.Errors.Keys);
        Assert.DoesNotContain("Nachname", problem.Errors.Keys);
    }

    [Theory]
    [InlineData("kurz1A")]            // zu kurz
    [InlineData("nurkleinbuchstaben1")] // kein Großbuchstabe
    [InlineData("OhneZiffernHier")]   // keine Ziffer
    public async Task Schwaches_Passwort_liefert_400_mit_Feld_Passwort(string passwort)
    {
        var email = KontoHelfer.NeueAdresse();

        var antwort = await _client.RegistrierenAsync(email, passwort);

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        var problem = await antwort.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(["Passwort"], problem.Errors.Keys);
        Assert.Empty(api.Emails.An(email));
    }

    [Fact]
    public async Task Schwaches_Passwort_liefert_auch_bei_vorhandener_Adresse_400()
    {
        // Sonst würde die Antwort verraten, dass es die Adresse schon gibt.
        var email = KontoHelfer.NeueAdresse();
        await _client.RegistrierenAsync(email);

        var antwort = await _client.RegistrierenAsync(email, "kurz1A");

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
    }

    [Fact]
    public async Task Link_aus_der_Email_bestaetigt_das_Konto()
    {
        var email = KontoHelfer.NeueAdresse();
        await _client.RegistrierenAsync(email);
        var (id, token) = KontoHelfer.BestaetigungsLink(api.Emails.An(email).Single());

        var antwort = await _client.EmailBestaetigenAsync(id, token);

        Assert.Equal(HttpStatusCode.NoContent, antwort.StatusCode);
        using var scope = api.Services.CreateScope();
        var benutzer = scope.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
        Assert.True((await benutzer.FindByIdAsync(id.ToString()))!.EmailConfirmed);
    }

    [Theory]
    [InlineData("falsch")]          // gültiges Base64Url, aber kein Token
    [InlineData("%%%kein-base64")]  // gar kein Base64Url
    public async Task Ungueltiger_Token_liefert_400_als_Problem_Details(string token)
    {
        var email = KontoHelfer.NeueAdresse();
        await _client.RegistrierenAsync(email);
        var (id, _) = KontoHelfer.BestaetigungsLink(api.Emails.An(email).Single());

        var antwort = await _client.EmailBestaetigenAsync(id, token);

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        Assert.Equal("application/problem+json", antwort.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Token_eines_anderen_Kontos_oder_unbekanntes_Konto_liefert_400()
    {
        var anna = KontoHelfer.NeueAdresse("anna");
        var bert = KontoHelfer.NeueAdresse("bert");
        await _client.RegistrierenAsync(anna);
        await _client.RegistrierenAsync(bert);
        var (annaId, _) = KontoHelfer.BestaetigungsLink(api.Emails.An(anna).Single());
        var (_, bertToken) = KontoHelfer.BestaetigungsLink(api.Emails.An(bert).Single());

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.EmailBestaetigenAsync(annaId, bertToken)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.EmailBestaetigenAsync(Guid.NewGuid(), bertToken)).StatusCode);
    }

    [Theory]
    [InlineData(23, HttpStatusCode.NoContent)]
    [InlineData(25, HttpStatusCode.BadRequest)]
    public async Task Bestaetigungslink_gilt_24_Stunden(int alterInStunden, HttpStatusCode erwartet)
    {
        var email = KontoHelfer.NeueAdresse();
        await _client.RegistrierenAsync(email);
        var (id, _) = KontoHelfer.BestaetigungsLink(api.Emails.An(email).Single());

        var token = await TokenMitAlterAsync(id, TimeSpan.FromHours(alterInStunden));

        Assert.Equal(erwartet, (await _client.EmailBestaetigenAsync(id, token)).StatusCode);
    }

    [Fact]
    public void Bestaetigung_hat_eigenen_Token_Provider_mit_24_Stunden()
    {
        var identity = api.Services.GetRequiredService<IOptions<IdentityOptions>>().Value;
        var provider = api.Services.GetRequiredService<IOptions<EmailBestaetigungTokenProviderOptionen>>().Value;

        Assert.Equal(EmailBestaetigungTokenProvider<Benutzer>.ProviderName, identity.Tokens.EmailConfirmationTokenProvider);
        Assert.Equal(TimeSpan.FromHours(24), provider.TokenLifespan);
        // Passwort-Reset bleibt beim Standard-Provider und kann unabhängig davon eingestellt werden.
        Assert.Equal(TokenOptions.DefaultProvider, identity.Tokens.PasswordResetTokenProvider);
    }

    [Fact]
    public async Task Bestaetigung_senden_schickt_neuen_Link_an_unbestaetigtes_Konto()
    {
        var email = KontoHelfer.NeueAdresse();
        await _client.RegistrierenAsync(email);

        var antwort = await _client.PostAsJsonAsync("/api/v1/konten/bestaetigung-senden", new { email });

        Assert.Equal(HttpStatusCode.Accepted, antwort.StatusCode);
        Assert.Equal(2, api.Emails.An(email).Count);
        var (id, token) = KontoHelfer.BestaetigungsLink(api.Emails.An(email).Last());
        Assert.Equal(HttpStatusCode.NoContent, (await _client.EmailBestaetigenAsync(id, token)).StatusCode);
    }

    [Fact]
    public async Task Bestaetigung_senden_antwortet_bei_unbekannter_und_bestaetigter_Adresse_gleich_ohne_Email()
    {
        var unbestaetigt = KontoHelfer.NeueAdresse();
        await _client.RegistrierenAsync(unbestaetigt);
        var bestaetigt = KontoHelfer.NeueAdresse();
        await _client.RegistriereUndBestaetigeAsync(api.Emails, bestaetigt);
        var unbekannt = KontoHelfer.NeueAdresse();

        var referenz = await _client.PostAsJsonAsync("/api/v1/konten/bestaetigung-senden", new { email = unbestaetigt });
        var beiBestaetigt = await _client.PostAsJsonAsync("/api/v1/konten/bestaetigung-senden", new { email = bestaetigt });
        var beiUnbekannt = await _client.PostAsJsonAsync("/api/v1/konten/bestaetigung-senden", new { email = unbekannt });

        foreach (var antwort in new[] { beiBestaetigt, beiUnbekannt })
        {
            Assert.Equal(HttpStatusCode.Accepted, antwort.StatusCode);
            Assert.Equal(await referenz.Content.ReadAsStringAsync(), await antwort.Content.ReadAsStringAsync());
        }
        Assert.Single(api.Emails.An(bestaetigt));   // nur die ursprüngliche Bestätigung
        Assert.Empty(api.Emails.An(unbekannt));
    }

    /// <summary>
    /// Baut einen Bestätigungs-Token, der vor <paramref name="alter"/> ausgestellt wurde. Der Token-Provider von
    /// Identity liest die Uhrzeit direkt (keine TimeProvider-Unterstützung), deshalb wird der Token hier im selben
    /// Format wie im DataProtectorTokenProvider erzeugt: Zeitpunkt, Benutzer-Id, Zweck, Security-Stamp.
    /// </summary>
    private async Task<string> TokenMitAlterAsync(Guid benutzerId, TimeSpan alter)
    {
        using var scope = api.Services.CreateScope();
        var benutzer = scope.ServiceProvider.GetRequiredService<UserManager<Benutzer>>();
        var b = (await benutzer.FindByIdAsync(benutzerId.ToString()))!;
        var schutz = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector(new EmailBestaetigungTokenProviderOptionen().Name);

        using var inhalt = new MemoryStream();
        await using (var schreiber = new BinaryWriter(inhalt, new UTF8Encoding(false), leaveOpen: true))
        {
            schreiber.Write(DateTimeOffset.UtcNow.Subtract(alter).UtcTicks);
            schreiber.Write(benutzerId.ToString());
            schreiber.Write(UserManager<Benutzer>.ConfirmEmailTokenPurpose);
            schreiber.Write(await benutzer.GetSecurityStampAsync(b) ?? "");
        }

        return KontoLinks.KodiereToken(Convert.ToBase64String(schutz.Protect(inhalt.ToArray())));
    }
}
