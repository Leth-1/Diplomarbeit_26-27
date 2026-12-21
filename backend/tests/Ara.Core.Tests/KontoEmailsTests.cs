using Ara.Core.Konten;

namespace Ara.Core.Tests;

public class KontoEmailsTests
{
    private const string Link = "http://localhost:5173/email-bestaetigen?benutzerId=1&token=abc";
    private const string PasswortVergessen = "http://localhost:5173/passwort-vergessen";

    [Fact]
    public void Bestaetigung_enthaelt_Link_Gueltigkeit_und_Empfaenger()
    {
        var n = KontoEmails.Bestaetigung("anna@uni.at", "Anna", Link);

        Assert.Equal("anna@uni.at", n.An);
        Assert.Contains("Hallo Anna", n.Text);
        Assert.Contains(Link, n.Text);
        Assert.Contains("24 Stunden", n.Text);
        Assert.Contains("href=\"http://localhost:5173/email-bestaetigen?benutzerId=1&amp;token=abc\"", n.Html);
    }

    [Fact]
    public void Html_maskiert_Namen_damit_kein_Code_in_die_Email_kommt()
    {
        var n = KontoEmails.Bestaetigung("anna@uni.at", "<script>", Link);

        Assert.DoesNotContain("<script>", n.Html);
        Assert.Contains("&lt;script&gt;", n.Html);
    }

    [Fact]
    public void Bereits_registriert_verweist_auf_Passwort_vergessen()
    {
        var n = KontoEmails.BereitsRegistriert("anna@uni.at", "Anna", PasswortVergessen, bestaetigungsLink: null);

        Assert.Equal("ARA: Du hast bereits ein Konto", n.Betreff);
        Assert.Contains(PasswortVergessen, n.Text);
        Assert.DoesNotContain("nicht bestätigt", n.Text);
    }

    [Fact]
    public void Bereits_registriert_aber_unbestaetigt_enthaelt_neuen_Bestaetigungslink()
    {
        var n = KontoEmails.BereitsRegistriert("anna@uni.at", "Anna", PasswortVergessen, Link);

        Assert.Contains("nicht bestätigt", n.Text);
        Assert.Contains(Link, n.Text);
    }
}
