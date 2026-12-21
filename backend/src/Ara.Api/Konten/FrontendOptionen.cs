namespace Ara.Api.Konten;

/// <summary>Abschnitt <c>Frontend</c>: wo das Vue-Frontend läuft. Daraus entstehen die Links in den E-Mails.</summary>
public class FrontendOptionen
{
    public const string Abschnitt = "Frontend";

    /// <summary>z. B. http://localhost:5173 in der Entwicklung, ohne Schrägstrich am Ende.</summary>
    public string BasisUrl { get; set; } = "";
}
