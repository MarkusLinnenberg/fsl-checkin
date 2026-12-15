using Microsoft.Data.Sqlite;
using Dapper;

namespace FSLCheckin.Database;

/// <summary>
/// Erstellt die SQLite-Datenbank beim ersten Start, bringt ältere Datenbanken auf den
/// aktuellen Stand und fügt in Debug-Builds Testdaten ein.
/// </summary>
public static class DatabaseInitializer
{
    public static void Initialize(string connectionString, bool mitTestdaten = false)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        ConfigureConnection(connection);
        CreateTables(connection);
        CreateIndices(connection);
        DatabaseMigrator.Migrate(connection);   // ältere Datenbanken auf den aktuellen Stand bringen

        // Reihenfolge ist wichtig: erst Beispieldaten (nur Debug) ...
        if (mitTestdaten)
            SeedData(connection);

        // ... dann fehlende Standardwerte ergänzen (bestehende Werte bleiben unverändert)
        EnsureDefaultSettings(connection);

        KursplanSeeder.Seed(connection);        // Kursplan anlegen, falls noch keine Kurse existieren
    }

    /// <summary>Legt fehlende Standard-Einstellungen an. Bereits vorhandene Werte bleiben unverändert.</summary>
    private static void EnsureDefaultSettings(SqliteConnection connection)
    {
        connection.Execute(@"
            INSERT OR IGNORE INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('max_trainer_pro_einheit', '2', 'Maximale Anzahl Trainer pro Kurseinheit');
            INSERT OR IGNORE INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('schnupper_max_nutzungen', '3', 'Maximale Nutzungen einer Schnupperkarte');
            INSERT OR IGNORE INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('vereinsname', 'Freizeit-Sportverein Lehen e.V.', 'Name des Vereins');
            INSERT OR IGNORE INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('sprache', 'de', 'UI-Sprache');
            INSERT OR IGNORE INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('db_version', '1', 'Schema-Version');
        ");

        // Das Admin-Passwort wird bewusst NICHT hier angelegt: Es wird beim ersten Klick
        // auf "Admin" festgelegt (siehe AdminLoginViewModel).
    }

    private static void ConfigureConnection(SqliteConnection connection)
    {
        connection.Execute("PRAGMA journal_mode=WAL;");
        connection.Execute("PRAGMA foreign_keys=ON;");
        connection.Execute("PRAGMA busy_timeout=5000;");
    }

    private static void CreateTables(SqliteConnection connection)
    {
        string sql = @"
            CREATE TABLE IF NOT EXISTS Trainer (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Vorname TEXT NOT NULL,
                Nachname TEXT NOT NULL,
                Barcode TEXT UNIQUE NOT NULL,
                Aktiv INTEGER NOT NULL DEFAULT 1,
                ErstelltAm TEXT NOT NULL DEFAULT (datetime('now','localtime')),
                GeaendertAm TEXT
            );

            CREATE TABLE IF NOT EXISTS Teilnehmer (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Vorname TEXT NOT NULL,
                Nachname TEXT NOT NULL,
                Barcode TEXT UNIQUE NOT NULL,
                Geburtsdatum TEXT,
                AusweisTyp TEXT NOT NULL DEFAULT 'regulaer'
                    CHECK (AusweisTyp IN ('regulaer', 'vorlaeufig', 'schnupper')),
                SchnupperAnzahl INTEGER NOT NULL DEFAULT 0,
                SchnupperMax INTEGER NOT NULL DEFAULT 3,
                Aktiv INTEGER NOT NULL DEFAULT 1,
                ErstelltAm TEXT NOT NULL DEFAULT (datetime('now','localtime')),
                GeaendertAm TEXT
            );

            CREATE TABLE IF NOT EXISTS Kurs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Bezeichnung TEXT NOT NULL,
                Sportart TEXT NOT NULL,
                Zielgruppe TEXT,
                Wochentag TEXT,
                Uhrzeit TEXT,
                ZusatzbeitragErforderlich INTEGER NOT NULL DEFAULT 0,
                ZusatzbeitragBezeichnung TEXT,
                Aktiv INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS TeilnehmerMitgliedschaft (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TeilnehmerId INTEGER NOT NULL REFERENCES Teilnehmer(Id) ON DELETE CASCADE,
                Sportart TEXT NOT NULL,
                GueltigAb TEXT,
                GueltigBis TEXT,
                UNIQUE(TeilnehmerId, Sportart)
            );

            CREATE TABLE IF NOT EXISTS Trainingseinheit (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                KursId INTEGER NOT NULL REFERENCES Kurs(Id),
                Datum TEXT NOT NULL,
                StartUhrzeit TEXT NOT NULL,
                EndeUhrzeit TEXT,
                Notiz TEXT
            );

            CREATE TABLE IF NOT EXISTS TrainerAnwesenheit (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TrainingseinheitId INTEGER NOT NULL REFERENCES Trainingseinheit(Id) ON DELETE CASCADE,
                TrainerId INTEGER NOT NULL REFERENCES Trainer(Id),
                CheckinUhrzeit TEXT NOT NULL,
                UNIQUE(TrainingseinheitId, TrainerId)
            );

            CREATE TABLE IF NOT EXISTS TeilnehmerAnwesenheit (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TrainingseinheitId INTEGER NOT NULL REFERENCES Trainingseinheit(Id) ON DELETE CASCADE,
                TeilnehmerId INTEGER NOT NULL REFERENCES Teilnehmer(Id),
                CheckinUhrzeit TEXT NOT NULL,
                HatZusatzbeitrag INTEGER,
                IstTrainerAlsTeilnehmer INTEGER NOT NULL DEFAULT 0,
                UNIQUE(TrainingseinheitId, TeilnehmerId)
            );

            CREATE TABLE IF NOT EXISTS Einstellungen (
                Schluessel TEXT PRIMARY KEY,
                Wert TEXT NOT NULL,
                Beschreibung TEXT
            );

            CREATE TABLE IF NOT EXISTS Protokoll (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Zeitstempel TEXT NOT NULL DEFAULT (datetime('now','localtime')),
                Aktion TEXT NOT NULL,
                Details TEXT,
                PersonTyp TEXT,
                PersonId INTEGER
            );
        ";

        connection.Execute(sql);
    }

    private static void CreateIndices(SqliteConnection connection)
    {
        string sql = @"
            CREATE INDEX IF NOT EXISTS idx_teilnehmer_barcode ON Teilnehmer(Barcode);
            CREATE INDEX IF NOT EXISTS idx_trainer_barcode ON Trainer(Barcode);
            CREATE INDEX IF NOT EXISTS idx_teilnehmer_name ON Teilnehmer(Nachname, Vorname);
            CREATE INDEX IF NOT EXISTS idx_trainingseinheit_datum ON Trainingseinheit(Datum);
            CREATE INDEX IF NOT EXISTS idx_trainingseinheit_kurs ON Trainingseinheit(KursId);
            CREATE INDEX IF NOT EXISTS idx_teilnehmer_anwesenheit_einheit ON TeilnehmerAnwesenheit(TrainingseinheitId);
            CREATE INDEX IF NOT EXISTS idx_trainer_anwesenheit_einheit ON TrainerAnwesenheit(TrainingseinheitId);
            CREATE UNIQUE INDEX IF NOT EXISTS ux_trainingseinheit_kurs_datum ON Trainingseinheit(KursId, Datum);
        ";

        connection.Execute(sql);
    }

    /// <summary>
    /// Testdaten für die Entwicklung (nur Debug-Builds).
    /// Die Kurse legt der KursplanSeeder an, das Admin-Passwort wird im Programm festgelegt.
    /// </summary>
    private static void SeedData(SqliteConnection connection)
    {
        int trainerCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Trainer;");
        if (trainerCount > 0)
            return;

        string sql = @"
            INSERT INTO Trainer (Vorname, Nachname, Barcode) VALUES ('Max', 'Mustermann', '99991');
            INSERT INTO Trainer (Vorname, Nachname, Barcode) VALUES ('Erika', 'Musterfrau', '10001');

            INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
            VALUES ('Anna', 'Schmidt', '20001', 'regulaer');
            INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
            VALUES ('Ben', 'Müller', '20002', 'regulaer');
            INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
            VALUES ('Clara', 'Weber', '20003', 'vorlaeufig');
            INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
            VALUES ('Schnuppergast', '', 'S0001', 'schnupper');

            INSERT INTO TeilnehmerMitgliedschaft (TeilnehmerId, Sportart) VALUES (1, 'Judo');
            INSERT INTO TeilnehmerMitgliedschaft (TeilnehmerId, Sportart) VALUES (2, 'Judo');

            INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('max_trainer_pro_einheit', '2', 'Maximale Anzahl Trainer pro Kurseinheit');
            INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('schnupper_max_nutzungen', '3', 'Maximale Nutzungen einer Schnupperkarte');
            INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('vereinsname', 'Freizeit-Sportverein Lehen e.V.', 'Name des Vereins');
            INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('sprache', 'de', 'UI-Sprache');
            INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
            VALUES ('db_version', '1', 'Schema-Version');
        ";

        connection.Execute(sql);
    }
}