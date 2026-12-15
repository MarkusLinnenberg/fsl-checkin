using System.Globalization;
using System.Text.RegularExpressions;
using Dapper;
using FSLCheckin.Helpers;
using Microsoft.Data.Sqlite;

namespace FSLCheckin.Services;

/// <summary>
/// Automatische Datensicherung der SQLite-Datenbank.
///
/// - "VACUUM INTO" erzeugt eine vollständige, konsistente Kopie, auch im WAL-Modus und während
///   laufender Eingaben. (Ein einfaches Kopieren der .db-Datei würde Änderungen aus der -wal-Datei verpassen.)
/// - Die Kopie entsteht zuerst als .tmp-Datei und wird geprüft. Erst danach ersetzt sie die Sicherung
///   des Tages. Eine fehlerhafte Kopie überschreibt so nie eine gute Sicherung.
/// - Pro Tag gibt es eine Datei (fsl-checkin_backup_JJJJ-MM-TT.db), die letzten 60 bleiben erhalten.
///
/// Alle Probleme werden im Ergebnis gemeldet - die Methoden werfen keine Exception.
/// </summary>
public class BackupService : IBackupService
{
    /// <summary>So viele Sicherungsdateien bleiben erhalten (je Trainingstag eine).</summary>
    public const int AnzahlAufbewahren = 60;

    private readonly string _connectionString;
    private readonly string _dateiStamm;     // "fsl-checkin" (Echtbetrieb) bzw. "fsl-checkin-dev" (Entwicklung)
    private readonly Regex _dateiMuster;
    private readonly object _sperre = new();

    public string DatenbankPfad { get; }
    public string BackupOrdner { get; }

    public BackupService(string datenbankPfad, string connectionString)
    {
        DatenbankPfad = datenbankPfad;
        _connectionString = connectionString;

        // Test- und Echt-Datenbank haben getrennte Sicherungsdateien
        _dateiStamm = Path.GetFileNameWithoutExtension(datenbankPfad);
        _dateiMuster = new Regex(
            "^" + Regex.Escape(_dateiStamm) + @"_backup_\d{4}-\d{2}-\d{2}\.db$",
            RegexOptions.IgnoreCase);

        BackupOrdner = Path.Combine(DatabasePathProvider.AppDataFolder, "Backups");
    }

    public Task<BackupErgebnis> SichernAsync(BackupAnlass anlass) => Task.Run(() => Sichern(anlass));

    public BackupErgebnis Sichern(BackupAnlass anlass)
    {
        lock (_sperre)   // nie zwei Sicherungen gleichzeitig (z. B. Kursende und Programmende)
        {
            var ergebnis = new BackupErgebnis();
            string? tempAufraeumen = null;

            try
            {
                Directory.CreateDirectory(BackupOrdner);
                TempDateienLoeschen();

                string heute = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                string ziel = Path.Combine(BackupOrdner, $"{_dateiStamm}_backup_{heute}.db");
                string temp = ziel + ".tmp";
                tempAufraeumen = temp;

                // 1. Konsistente Momentaufnahme der laufenden Datenbank
                using (var db = new SqliteConnection(_connectionString))
                {
                    db.Open();
                    db.Execute("VACUUM INTO '" + temp.Replace("'", "''") + "';");
                }

                // 2. Kopie prüfen - eine fehlerhafte Kopie darf nie eine gute Sicherung ersetzen
                string? problem = PruefeDatei(temp);
                if (problem != null)
                    throw new InvalidOperationException(problem);

                // 3. Erst jetzt die Sicherung des Tages ersetzen
                MitWiederholung(() => File.Move(temp, ziel, overwrite: true));
                tempAufraeumen = null;

                ergebnis.Ok = true;
                ergebnis.Datei = ziel;

                AeltereLoeschen();
            }
            catch (Exception ex)
            {
                ergebnis.Fehler = ex.Message;
                TempLoeschen(tempAufraeumen);
            }

            // Protokoll: manuelle Sicherungen immer, automatische nur bei Problemen
            if (anlass == BackupAnlass.Manuell || !ergebnis.Ok)
            {
                Protokollieren(
                    ergebnis.Ok ? "Datensicherung erstellt" : "Datensicherung fehlgeschlagen",
                    $"Anlass: {anlass}" + (ergebnis.Fehler != null ? $", Fehler: {ergebnis.Fehler}" : ""));
            }

            return ergebnis;
        }
    }

    public BackupStatus GetStatus()
    {
        var status = new BackupStatus { DatenbankPfad = DatenbankPfad, BackupOrdner = BackupOrdner };

        try
        {
            var dateien = SicherungsDateien();
            status.Anzahl = dateien.Count;
            if (dateien.Count > 0)
                status.LetzteSicherung = dateien.Max(p => File.GetLastWriteTime(p));
        }
        catch (Exception)
        {
            // Status ist nur eine Anzeige - Fehler hier sind nicht kritisch
        }

        return status;
    }

    // ------------------------------------------------------------------
    // Hilfsmethoden
    // ------------------------------------------------------------------

    /// <summary>Alle Sicherungsdateien dieser Datenbank im Sicherungsordner.</summary>
    private List<string> SicherungsDateien()
    {
        if (!Directory.Exists(BackupOrdner))
            return new List<string>();

        return Directory.GetFiles(BackupOrdner, _dateiStamm + "_backup_*.db")
            .Where(p => _dateiMuster.IsMatch(Path.GetFileName(p)))
            .ToList();
    }

    /// <summary>Prüft eine Sicherungsdatei. Rückgabe: null = in Ordnung, sonst die Fehlermeldung.</summary>
    private static string? PruefeDatei(string pfad)
    {
        try
        {
            var verbindung = new SqliteConnectionStringBuilder
            {
                DataSource = pfad,
                Mode = SqliteOpenMode.ReadWrite,
                Pooling = false      // die Datei muss nach dem Schließen sofort frei sein
            }.ToString();

            using var db = new SqliteConnection(verbindung);
            db.Open();

            // Sicherung soll eine einzelne Datei sein (ohne -wal und -shm)
            db.Execute("PRAGMA journal_mode=DELETE;");

            string? pruefung = db.ExecuteScalar<string?>("PRAGMA integrity_check;");
            if (!string.Equals(pruefung, "ok", StringComparison.OrdinalIgnoreCase))
                return "Die Prüfung der Sicherungsdatei meldet einen Fehler (" + pruefung + ").";

            int tabellen = db.ExecuteScalar<int>(@"
                SELECT COUNT(*) FROM sqlite_master
                WHERE type = 'table'
                  AND name IN ('Trainer', 'Teilnehmer', 'Kurs', 'Trainingseinheit', 'TeilnehmerAnwesenheit');");
            if (tabellen < 5)
                return "Die Sicherungsdatei enthält nicht die erwarteten Tabellen.";

            return null;
        }
        catch (Exception ex)
        {
            return "Die Sicherungsdatei kann nicht gelesen werden: " + ex.Message;
        }
    }

    /// <summary>Löscht alles über die letzten 60 Sicherungen hinaus (das Datum steht im Dateinamen).</summary>
    private void AeltereLoeschen()
    {
        try
        {
            var ueberzaehlige = SicherungsDateien()
                .OrderByDescending(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase)
                .Skip(AnzahlAufbewahren)
                .ToList();

            foreach (string datei in ueberzaehlige)
                File.Delete(datei);
        }
        catch (Exception)
        {
            // Aufräumen ist nicht kritisch
        }
    }

    /// <summary>Entfernt Reste abgebrochener Sicherungen (.tmp).</summary>
    private void TempDateienLoeschen()
    {
        try
        {
            foreach (string datei in Directory.GetFiles(BackupOrdner, _dateiStamm + "_backup_*.db.tmp"))
                TempLoeschen(datei);
        }
        catch (Exception)
        {
            // nicht kritisch
        }
    }

    private static void TempLoeschen(string? datei)
    {
        if (datei == null)
            return;

        foreach (string pfad in new[] { datei, datei + "-wal", datei + "-shm", datei + "-journal" })
        {
            try
            {
                if (File.Exists(pfad))
                    File.Delete(pfad);
            }
            catch (Exception)
            {
                // nicht kritisch
            }
        }
    }

    /// <summary>Wiederholt eine Dateioperation, falls die Datei kurz gesperrt ist (z. B. durch den Virenscanner).</summary>
    private static void MitWiederholung(Action aktion)
    {
        for (int versuch = 1; ; versuch++)
        {
            try
            {
                aktion();
                return;
            }
            catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && versuch < 3)
            {
                Thread.Sleep(300);
            }
        }
    }

    private void Protokollieren(string aktion, string? details)
    {
        try
        {
            using var db = new SqliteConnection(_connectionString);
            db.Open();
            db.Execute(
                "INSERT INTO Protokoll (Aktion, Details) VALUES (@Aktion, @Details)",
                new { Aktion = aktion, Details = details });
        }
        catch (Exception)
        {
            // Das Protokoll darf eine Sicherung nie verhindern
        }
    }
}