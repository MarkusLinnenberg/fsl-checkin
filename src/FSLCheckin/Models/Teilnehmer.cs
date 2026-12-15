namespace FSLCheckin.Models;

/// <summary>
/// Repräsentiert einen Teilnehmer (Vereinsmitglied, vorläufig oder Schnuppergast).
/// </summary>
public class Teilnehmer
{
    public int Id { get; set; }
    public string Vorname { get; set; } = string.Empty;
    public string Nachname { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string? Geburtsdatum { get; set; }
    public string AusweisTyp { get; set; } = "regulaer";
    public int SchnupperAnzahl { get; set; } = 0;
    public int SchnupperMax { get; set; } = 3;
    public bool Aktiv { get; set; } = true;
    public DateTime ErstelltAm { get; set; }
    public DateTime? GeaendertAm { get; set; }

    public string VollerName => $"{Vorname} {Nachname}";
    public string ListenName => $"{Nachname}, {Vorname}";
    public bool SchnupperkarteGueltig => SchnupperAnzahl < SchnupperMax;
    public bool IstSchnupperkarte => AusweisTyp == "schnupper";
    public bool IstVorlaeufig => AusweisTyp == "vorlaeufig";
}