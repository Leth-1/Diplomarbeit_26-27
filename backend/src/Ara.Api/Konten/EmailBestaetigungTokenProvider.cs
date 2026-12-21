using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Ara.Api.Konten;

/// <summary>
/// Eigener Token-Provider nur für die E-Mail-Bestätigung, Link 24 Stunden gültig.
/// Grund: Der Standard-Provider von Identity ("Default") ist auch für den Passwort-Reset zuständig.
/// Wenn dessen Gültigkeit später verkürzt wird (Reset-Links sollen kurz gelten), bleibt die Bestätigung bei 24 Stunden.
/// </summary>
public class EmailBestaetigungTokenProvider<TUser>(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<EmailBestaetigungTokenProviderOptionen> optionen,
    ILogger<DataProtectorTokenProvider<TUser>> logger)
    : DataProtectorTokenProvider<TUser>(dataProtectionProvider, optionen, logger)
    where TUser : class
{
    /// <summary>Name, unter dem der Provider bei Identity registriert ist.</summary>
    public const string ProviderName = "EmailBestaetigung";
}

/// <summary>Einstellungen für <see cref="EmailBestaetigungTokenProvider{TUser}"/>.</summary>
public class EmailBestaetigungTokenProviderOptionen : DataProtectionTokenProviderOptions
{
    public EmailBestaetigungTokenProviderOptionen()
    {
        // Eigener Name trennt die Schlüssel von denen des Standard-Providers.
        Name = "EmailBestaetigungTokenProvider";
        TokenLifespan = Ara.Core.Konten.KontoEmails.BestaetigungGueltig;
    }
}
