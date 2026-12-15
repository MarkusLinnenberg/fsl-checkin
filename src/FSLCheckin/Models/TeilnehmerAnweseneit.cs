namespace FSLCheckin.Models;

/// <summary>
/// Dokumentiert welcher Teilnehmer bei einer Einheit anwesend war.
/// </summary>
public class TeilnehmerAnwesenheit
{
    public int Id { get; set; }
    public int TrainingseinheitId { get; set; }
    public int TeilnehmerId { get; set; }
    public string CheckinUhrzeit { get; set; } = string.Empty;
    public bool? HatZusatzbeitrag { get; set; }
    public bool IstTrainerAlsTeilnehmer { get; set; } = false;

    // Navigation Properties für die Anzeige
    public string? Vorname { get; set; }
    public string? Nachname { get; set; }
    public string? AusweisTyp { get; set; }
    public int? SchnupperAnzahl { get; set; }
    public int? SchnupperMax { get; set; }
}