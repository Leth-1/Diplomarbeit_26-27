using Ara.Api.Einrichtung;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Ara.Api.Tests.Infrastruktur;

/// <summary>
/// API mit zusätzlichen Test-Endpunkten, damit die Rollenprüfung (403) schon getestet werden kann,
/// bevor es echte Endpunkte nur für das Personal gibt. Läuft nur in den Tests, nicht in der App.
/// </summary>
public class RollenTestFactory : AraApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
            services.AddControllers().AddApplicationPart(typeof(RollenTestController).Assembly));
    }
}

[ApiController]
[Route("api/v1/test-rollen")]
public class RollenTestController : ControllerBase
{
    [HttpGet("nur-personal")]
    [Authorize(Policy = Berechtigungen.NurPersonal)]
    public IActionResult NurPersonal() => Ok();

    [HttpGet("nur-studierende")]
    [Authorize(Policy = Berechtigungen.NurStudierende)]
    public IActionResult NurStudierende() => Ok();

    /// <summary>Ohne Attribut: RequireAuthorization() aus Program.cs verlangt trotzdem eine Anmeldung.</summary>
    [HttpGet("ohne-attribut")]
    public IActionResult OhneAttribut() => Ok();
}
