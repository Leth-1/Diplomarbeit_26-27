using Ara.Core.Benachrichtigungen;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ara.Api.Tests.Infrastruktur;

/// <summary>
/// Startet die echte API im Test, aber mit einer eigenen SQLite-Datenbank im Arbeitsspeicher.
/// E-Mails gehen nicht hinaus, sondern landen in <see cref="Emails"/>.
/// Verwendung: public class XyzTests(AraApiFactory api) : IClassFixture&lt;AraApiFactory&gt;
/// </summary>
public class AraApiFactory : WebApplicationFactory<Program>
{
    // Gemeinsam genutzte In-Memory-Datenbank: lebt, solange diese Verbindung offen ist.
    private readonly string _connectionString =
        $"Data Source=file:ara-test-{Guid.NewGuid():N}?mode=memory&cache=shared";
    private readonly SqliteConnection _halteVerbindung;

    /// <summary>Alle E-Mails, die die API in diesem Testlauf verschickt hat.</summary>
    public FakeEmailVersand Emails { get; } = new();

    /// <summary>Erlaubte Anfragen pro Minute an Anmelden und Registrieren. Abgeleitete Factorys können das senken.</summary>
    protected virtual int KontenAnfragenProFenster => 100_000;

    public AraApiFactory()
    {
        _halteVerbindung = new SqliteConnection(_connectionString);
        _halteVerbindung.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Ara", _connectionString);
        // Alle Testanfragen kommen von derselben (leeren) IP-Adresse. Damit die Begrenzung keine anderen Tests
        // stört, ist sie hier praktisch aus. Den 429-Fall prüft AnfrageBegrenzungTests mit einem kleinen Wert.
        builder.UseSetting("AnfrageBegrenzung:KontenAnfragenProFenster", KontenAnfragenProFenster.ToString());

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailVersand>();
            services.AddSingleton<IEmailVersand>(Emails);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _halteVerbindung.Dispose();
    }
}
