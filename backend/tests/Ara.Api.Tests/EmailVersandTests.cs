using Ara.Api.Tests.Infrastruktur;
using Ara.Core.Benachrichtigungen;
using Ara.Infrastructure.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Ara.Api.Tests;

public class EmailVersandTests(AraApiFactory api) : IClassFixture<AraApiFactory>
{
    private static readonly EmailOptionen Optionen = new()
    {
        Absender = "noreply@ara.localhost",
        AbsenderName = "ARA Ordination",
    };

    [Fact]
    public void Mime_Nachricht_hat_Absender_Empfaenger_und_Betreff()
    {
        var mime = SmtpEmailVersand.ErstelleMimeNachricht(
            new EmailNachricht("anna@uni.at", "Hallo", "Text"), Optionen);

        var absender = Assert.Single(mime.From.Mailboxes);
        Assert.Equal("noreply@ara.localhost", absender.Address);
        Assert.Equal("ARA Ordination", absender.Name);
        Assert.Equal("anna@uni.at", Assert.Single(mime.To.Mailboxes).Address);
        Assert.Equal("Hallo", mime.Subject);
        Assert.Equal("Text", mime.TextBody?.TrimEnd());
        Assert.Null(mime.HtmlBody);
    }

    [Fact]
    public void Mime_Nachricht_mit_Html_enthaelt_Text_und_Html_als_Alternativen()
    {
        var mime = SmtpEmailVersand.ErstelleMimeNachricht(
            new EmailNachricht("anna@uni.at", "Hallo", "Text", "<p>Text</p>"), Optionen);

        Assert.IsType<MultipartAlternative>(mime.Body);
        Assert.Equal("Text", mime.TextBody?.TrimEnd());
        Assert.Equal("<p>Text</p>", mime.HtmlBody?.TrimEnd());
    }

    [Fact]
    public void Ohne_Absender_gibt_es_eine_verstaendliche_Fehlermeldung()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => SmtpEmailVersand.ErstelleMimeNachricht(
            new EmailNachricht("anna@uni.at", "Hallo", "Text"), new EmailOptionen()));

        Assert.Contains("Email:Absender", ex.Message);
    }

    [Fact]
    public void Entwicklung_zeigt_auf_Mailpit()
    {
        var optionen = api.Services.GetRequiredService<IOptions<EmailOptionen>>().Value;

        Assert.Equal("localhost", optionen.SmtpHost);
        Assert.Equal(1025, optionen.SmtpPort);
        Assert.False(optionen.StartTls);
    }

    [Fact]
    public void In_den_Tests_ersetzt_die_Attrappe_den_echten_Versand()
    {
        using var scope = api.Services.CreateScope();

        Assert.Same(api.Emails, scope.ServiceProvider.GetRequiredService<IEmailVersand>());
    }
}
