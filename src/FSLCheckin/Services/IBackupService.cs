namespace FSLCheckin.Services;

/// <summary>Anlass einer Datensicherung (steht im Protokoll).</summary>
public enum BackupAnlass
{
    Programmstart,
    Kursende,
    Programmende,
    Manuell
}

/// <summary>Ergebnis einer Datensicherung. Probleme stehen hier - es wird keine Exception geworfen.</summary>
public class BackupErgebnis
{
    public bool Ok { get; set; }

    /// <summary>Pfad der Sicherungsdatei (nur bei Erfolg).</summary>
    public string? Datei { get; set; }

    /// <summary>Technische Fehlermeldung für Admin und Protokoll (nicht für Trainer gedacht).</summary>
    public string? Fehler { get; set; }

    /// <summary>Kurzer, verständlicher Text für die Anzeige.</summary>
    public string Zusammenfassung => Ok
        ? "💾 Datensicherung gespeichert."
        : "❌ Die Datensicherung ist fehlgeschlagen. Bitte den Admin informieren.";
}

/// <summary>Stand der vorhandenen Sicherungen (für die Admin-Seite).</summary>
public class BackupStatus
{
    public string DatenbankPfad { get; set; } = string.Empty;
    public string BackupOrdner { get; set; } = string.Empty;
    public int Anzahl { get; set; }
    public DateTime? LetzteSicherung { get; set; }
}

public interface IBackupService
{
    string DatenbankPfad { get; }
    string BackupOrdner { get; }

    /// <summary>Sichert sofort (blockiert kurz). Wirft keine Exception.</summary>
    BackupErgebnis Sichern(BackupAnlass anlass);

    /// <summary>Wie Sichern, läuft aber im Hintergrund.</summary>
    Task<BackupErgebnis> SichernAsync(BackupAnlass anlass);

    BackupStatus GetStatus();
}