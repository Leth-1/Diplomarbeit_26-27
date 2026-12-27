using Ara.Api.Einrichtung;
using Ara.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ---------- Dienste ----------
builder.Services.AddControllers();
builder.Services.AddProblemDetails();   // Fehler als Problem Details (RFC 9457)
builder.Services.AddAraOpenApi();       // OpenAPI-Beschreibung, daraus erzeugt das Frontend die TypeScript-Typen (backend/openapi/)

builder.Services.AddInfrastruktur();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddAraAnmeldung();     // Identity mit Cookie, siehe Einrichtung/AnmeldungEinrichtung.cs
builder.Services.AddAraBerechtigungen();     // Rollen-Richtlinien (A06), siehe Einrichtung/Berechtigungen.cs
builder.Services.AddAraAnfrageBegrenzung();  // Rate Limiting für Anmelden und Registrieren (429)

var app = builder.Build();

// ---------- Datenbank ----------
// Beim Build startet das OpenAPI-Werkzeug (GetDocument.Insider) die App nur, um die Endpunkte zu lesen.
// Dann keine Datenbank anlegen und keine Migrationen einspielen.
if (!OpenApiEinrichtung.LaeuftAlsDokumentGenerator)
    await app.Services.InitialisiereDatenbankAsync();

// ---------- Pipeline ----------
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();                      // /openapi/v1.json
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "ARA API v1"));  // /swagger
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Jeder Controller-Endpunkt verlangt eine Anmeldung, außer er hat [AllowAnonymous] (A06).
app.MapControllers().RequireAuthorization();

app.Run();

// Damit die Integrationstests (WebApplicationFactory<Program>) die Klasse finden.
public partial class Program;
