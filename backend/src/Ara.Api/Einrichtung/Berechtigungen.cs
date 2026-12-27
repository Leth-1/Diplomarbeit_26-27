using Ara.Core.Konten;

namespace Ara.Api.Einrichtung;

/// <summary>
/// Wer welchen Endpunkt aufrufen darf (F02, Abnahmekriterium A06).
/// <list type="bullet">
/// <item>Standard: Jeder Controller-Endpunkt verlangt eine Anmeldung (<c>MapControllers().RequireAuthorization()</c> in Program.cs).
/// Wer ein Attribut vergisst, bekommt 401, nicht offene Daten. Unbekannte Pfade bleiben 404.</item>
/// <item>Öffentlich nur mit <c>[AllowAnonymous]</c>, z. B. Registrieren und Anmelden.</item>
/// <item>Nur eine Rolle: <c>[Authorize(Policy = Berechtigungen.NurPersonal)]</c> bzw. <see cref="NurStudierende"/>. Falsche Rolle: 403.</item>
/// <item>Eigene Daten: Studierende sehen nur ihre eigenen Datensätze; fremde liefern 404 (wird im jeweiligen Endpunkt geprüft).</item>
/// </list>
/// Jeder neue Endpunkt muss in <c>BerechtigungenTests.Regeln</c> eingetragen werden, sonst schlägt der Test fehl.
/// </summary>
public static class Berechtigungen
{
    public const string NurPersonal = "NurPersonal";
    public const string NurStudierende = "NurStudierende";

    public static IServiceCollection AddAraBerechtigungen(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(NurPersonal, p => p.RequireAuthenticatedUser().RequireRole(Rollen.Personal))
            .AddPolicy(NurStudierende, p => p.RequireAuthenticatedUser().RequireRole(Rollen.Studierende));
        return services;
    }
}
