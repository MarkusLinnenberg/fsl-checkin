namespace FSLCheckin.Models;

/// <summary>
/// Repräsentiert einen Trainer des Vereins.
/// </summary>
public class Trainer
{
    public int Id { get; set; }
    public string Vorname { get; set; } = string.Empty;
    public string Nachname { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public bool Aktiv { get; set; } = true;
    public DateTime ErstelltAm { get; set; }
    public DateTime? GeaendertAm { get; set; }

    public string VollerName => $"{Vorname} {Nachname}";
    public string ListenName => $"{Nachname}, {Vorname}";
}