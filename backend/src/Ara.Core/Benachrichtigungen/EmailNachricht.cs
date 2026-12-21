namespace Ara.Core.Benachrichtigungen;

/// <summary>Eine E-Mail an genau eine Person.</summary>
/// <param name="An">E-Mail-Adresse der Empfängerin oder des Empfängers.</param>
/// <param name="Betreff">Betreffzeile.</param>
/// <param name="Text">Inhalt als reiner Text (wird immer mitgeschickt).</param>
/// <param name="Html">Optional derselbe Inhalt als HTML.</param>
public record EmailNachricht(string An, string Betreff, string Text, string? Html = null);
