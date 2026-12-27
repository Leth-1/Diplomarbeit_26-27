using Ara.Api.Konten;
using Ara.Core.Konten;
using Ara.Infrastructure.Persistenz;
using Microsoft.AspNetCore.Identity;

namespace Ara.Api.Einrichtung;

public static class AnmeldungEinrichtung
{
    /// <summary>
    /// ASP.NET Core Identity mit Cookie (F01, F02), Token-Provider für die E-Mail-Bestätigung
    /// und die Links in den Konto-E-Mails.
    /// </summary>
    public static IServiceCollection AddAraAnmeldung(this IServiceCollection services)
    {
        services
            .AddIdentityCore<Benutzer>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.SignIn.RequireConfirmedEmail = true;
                o.Password.RequiredLength = 10;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                // Bestätigungslinks 24 Stunden gültig, unabhängig vom Standard-Provider (siehe EmailBestaetigungTokenProvider).
                o.Tokens.EmailConfirmationTokenProvider = EmailBestaetigungTokenProvider<Benutzer>.ProviderName;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AraDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddTokenProvider<EmailBestaetigungTokenProvider<Benutzer>>(EmailBestaetigungTokenProvider<Benutzer>.ProviderName);

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = "ara.auth";
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.SlidingExpiration = true;
            o.ExpireTimeSpan = TimeSpan.FromHours(8);
            // Eine API leitet nicht auf eine Login-Seite um, sondern antwortet mit 401 bzw. 403.
            o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
            o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
        });
        // Berechtigungen (Rollen, Fallback-Richtlinie): siehe Berechtigungen.cs

        services.AddOptions<FrontendOptionen>().BindConfiguration(FrontendOptionen.Abschnitt);
        services.AddSingleton<KontoLinks>();

        return services;
    }
}
