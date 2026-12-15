namespace FSLCheckin.Models;

/// <summary>
/// Ein Schlüssel-Wert-Paar für Systemeinstellungen.
/// </summary>
public class Einstellung
{
    public string Schluessel { get; set; } = string.Empty;
    public string Wert { get; set; } = string.Empty;
    public string? Beschreibung { get; set; }
}