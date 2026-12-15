namespace FSLCheckin.Models;

/// <summary>
/// Repräsentiert einen Kurs/eine Trainingsgruppe.
/// Zeiten stehen im Format "HH:mm" (24 Stunden).
/// </summary>
public class Kurs
{
    public int Id { get; set; }
    public string Bezeichnung { get; set; } = string.Empty;
    public string Sportart { get; set; } = string.Empty;
    public string? Zielgruppe { get; set; }
    public string? Wochentag { get; set; }

    /// <summary>Beginn laut Kursplan, z. B. "17:30".</summary>
    public string? Uhrzeit { get; set; }

    /// <summary>Ende laut Kursplan, z. B. "19:00". Grundlage für die Abrechnung nach Kurszeit.</summary>
    public string? EndeUhrzeit { get; set; }

    /// <summary>
    /// SQLite speichert bool als INTEGER (0/1).
    /// Dapper mappt int zuverlässiger als bool bei SQLite.
    /// </summary>
    public int ZusatzbeitragErforderlich { get; set; } = 0;

    public string? ZusatzbeitragBezeichnung { get; set; }

    /// <summary>1 = Aufnahmestopp: In diesem Kurs werden keine Schnupperkarten angenommen.</summary>
    public int Aufnahmestopp { get; set; } = 0;

    /// <summary>Maximale Anzahl Trainer pro Einheit dieses Kurses.</summary>
    public int MaxTrainer { get; set; } = 2;

    public int Aktiv { get; set; } = 1;

    // --- Bequeme Eigenschaften für Anzeige und Logik ---
    public bool IstZusatzbeitragErforderlich => ZusatzbeitragErforderlich != 0;
    public bool IstAufnahmestopp => Aufnahmestopp != 0;
    public bool IstAktiv => Aktiv != 0;

    /// <summary>Kurszeit zur Anzeige, z. B. "17:30–19:00".</summary>
    public string ZeitText =>
        string.IsNullOrEmpty(EndeUhrzeit) ? (Uhrzeit ?? "") : $"{Uhrzeit}–{EndeUhrzeit}";

    public string Anzeigename => $"{Bezeichnung}  {Wochentag} {ZeitText}".TrimEnd();
}