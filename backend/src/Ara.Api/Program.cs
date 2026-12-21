using Ara.Api.Einrichtung;
using Ara.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ---------- Dienste ----------
builder.Services.AddControllers();
builder.Services.AddProblemDetails();   // Fehler als Problem Details (RFC 9457)
builder.Services.AddOpenApi("v1");      // OpenAPI-Beschreibung, daraus erzeugt Omar die TypeScript-Typen

builder.Services.AddInfrastruktur();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddAraAnmeldung();     // Identity mit Cookie, siehe Einrichtung/AnmeldungEinrichtung.cs
builder.Services.AddAraAnfrageBegrenzung();  // Rate Limiting für Anmelden und Registrieren (429)

var app = builder.Build();

// ---------- Datenbank ----------
await app.Services.InitialisiereDatenbankAsync();

// ---------- Pipeline ----------
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                                       // /openapi/v1.json
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "ARA API v1"));  // /swagger
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Damit die Integrationstests (WebApplicationFactory<Program>) die Klasse finden.
public partial class Program;
