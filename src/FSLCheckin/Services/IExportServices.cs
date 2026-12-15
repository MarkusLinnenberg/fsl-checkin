namespace FSLCheckin.Services;

/// <summary>
/// Interface für CSV- und PDF-Export.
/// </summary>
public interface IExportService
{
    Task ExportCsvAsync<T>(IEnumerable<T> daten, string dateipfad);
    Task ExportTrainerStundenPdfAsync(IEnumerable<TrainerEinheitEintrag> daten, string dateipfad, string zeitraum, string? trainerFilter = null);
    Task ExportTeilnehmerAnwesenheitPdfAsync(IEnumerable<TeilnehmerBesuchEintrag> daten, string dateipfad, string zeitraum, string? kursFilter = null);
    Task ExportKursAuslastungPdfAsync(IEnumerable<KursAuslastungEintrag> daten, string dateipfad, string zeitraum);
}

// === DTOs für Auswertungen ===

/// <summary>
/// Eine einzelne Kursleitung eines Trainers (pro Zeile ein Termin).
/// </summary>
public class TrainerEinheitEintrag
{
    public int TrainerId { get; set; }
    public string TrainerName { get; set; } = string.Empty;
    public string Kurs { get; set; } = string.Empty;
    public string Datum { get; set; } = string.Empty;
    public string Uhrzeit { get; set; } = string.Empty;
}

/// <summary>
/// Ein einzelner Besuch eines Teilnehmers (pro Zeile ein Termin).
/// </summary>
public class TeilnehmerBesuchEintrag
{
    public int TeilnehmerId { get; set; }
    public string TeilnehmerName { get; set; } = string.Empty;
    public string Kurs { get; set; } = string.Empty;
    public string Datum { get; set; } = string.Empty;
    public string Uhrzeit { get; set; } = string.Empty;
}

/// <summary>
/// Zusammenfassung der Kurs-Auslastung.
/// </summary>
public class KursAuslastungEintrag
{
    public string Kurs { get; set; } = string.Empty;
    public int AnzahlEinheiten { get; set; }
    public double DurchschnittTeilnehmer { get; set; }
    public int MinTeilnehmer { get; set; }
    public int MaxTeilnehmer { get; set; }
}