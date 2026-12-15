using Microsoft.Data.Sqlite;
using Dapper;
using FSLCheckin.Models;

namespace FSLCheckin.Services;

/// <summary>
/// Implementiert alle Datenbankoperationen mit SQLite und Dapper.
/// </summary>
public class DatabaseService : IDatabaseService
{
    private readonly string _connectionString;

    public DatabaseService(string connectionString)
    {
        _connectionString = connectionString;
    }

    private SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        connection.Execute("PRAGMA foreign_keys=ON;");
        connection.Execute("PRAGMA busy_timeout=5000;");
        return connection;
    }

    // === TRAINER ===

    public async Task<Trainer?> GetTrainerByBarcodeAsync(string barcode)
    {
        using var db = CreateConnection();
        return await db.QueryFirstOrDefaultAsync<Trainer>(
            "SELECT * FROM Trainer WHERE Barcode = @Barcode AND Aktiv = 1",
            new { Barcode = barcode });
    }

    public async Task<Trainer?> GetTrainerByIdAsync(int id)
    {
        using var db = CreateConnection();
        return await db.QueryFirstOrDefaultAsync<Trainer>(
            "SELECT * FROM Trainer WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<IEnumerable<Trainer>> GetAlleTrainerAsync(bool nurAktive = true)
    {
        using var db = CreateConnection();
        string sql = nurAktive
            ? "SELECT * FROM Trainer WHERE Aktiv = 1 ORDER BY Nachname, Vorname"
            : "SELECT * FROM Trainer ORDER BY Nachname, Vorname";
        return await db.QueryAsync<Trainer>(sql);
    }

    public async Task<int> TrainerAnlegenAsync(Trainer trainer)
    {
        using var db = CreateConnection();
        return await db.ExecuteScalarAsync<int>(@"
            INSERT INTO Trainer (Vorname, Nachname, Barcode)
            VALUES (@Vorname, @Nachname, @Barcode);
            SELECT last_insert_rowid();", trainer);
    }

    public async Task TrainerAktualisierenAsync(Trainer trainer)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(@"
            UPDATE Trainer 
            SET Vorname = @Vorname, Nachname = @Nachname, Barcode = @Barcode, 
                Aktiv = @Aktiv, GeaendertAm = datetime('now','localtime')
            WHERE Id = @Id", trainer);
    }

    // === TEILNEHMER ===

    public async Task<Teilnehmer?> GetTeilnehmerByBarcodeAsync(string barcode)
    {
        using var db = CreateConnection();
        return await db.QueryFirstOrDefaultAsync<Teilnehmer>(
            "SELECT * FROM Teilnehmer WHERE Barcode = @Barcode AND Aktiv = 1",
            new { Barcode = barcode });
    }

    public async Task<Teilnehmer?> GetTeilnehmerByIdAsync(int id)
    {
        using var db = CreateConnection();
        return await db.QueryFirstOrDefaultAsync<Teilnehmer>(
            "SELECT * FROM Teilnehmer WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<IEnumerable<Teilnehmer>> GetAlleTeilnehmerAsync(bool nurAktive = true)
    {
        using var db = CreateConnection();
        string sql = nurAktive
            ? "SELECT * FROM Teilnehmer WHERE Aktiv = 1 ORDER BY Nachname, Vorname"
            : "SELECT * FROM Teilnehmer ORDER BY Nachname, Vorname";
        return await db.QueryAsync<Teilnehmer>(sql);
    }

    public async Task<IEnumerable<Teilnehmer>> SucheTeilnehmerAsync(string suchbegriff)
    {
        using var db = CreateConnection();
        string pattern = $"%{suchbegriff}%";
        return await db.QueryAsync<Teilnehmer>(@"
            SELECT * FROM Teilnehmer 
            WHERE Aktiv = 1 
              AND (Vorname LIKE @Pattern COLLATE NOCASE
                OR Nachname LIKE @Pattern COLLATE NOCASE
                OR Barcode LIKE @Pattern)
            ORDER BY Nachname, Vorname
            LIMIT 50", new { Pattern = pattern });
    }

    public async Task<int> TeilnehmerAnlegenAsync(Teilnehmer teilnehmer)
    {
        using var db = CreateConnection();
        return await db.ExecuteScalarAsync<int>(@"
            INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, Geburtsdatum, AusweisTyp, SchnupperAnzahl, SchnupperMax)
            VALUES (@Vorname, @Nachname, @Barcode, @Geburtsdatum, @AusweisTyp, @SchnupperAnzahl, @SchnupperMax);
            SELECT last_insert_rowid();", teilnehmer);
    }

    public async Task TeilnehmerAktualisierenAsync(Teilnehmer teilnehmer)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(@"
            UPDATE Teilnehmer 
            SET Vorname = @Vorname, Nachname = @Nachname, Barcode = @Barcode,
                Geburtsdatum = @Geburtsdatum, AusweisTyp = @AusweisTyp,
                SchnupperAnzahl = @SchnupperAnzahl, SchnupperMax = @SchnupperMax,
                Aktiv = @Aktiv, GeaendertAm = datetime('now','localtime')
            WHERE Id = @Id", teilnehmer);
    }

    public async Task SchnupperAnzahlErhoehenAsync(int teilnehmerId)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            "UPDATE Teilnehmer SET SchnupperAnzahl = SchnupperAnzahl + 1 WHERE Id = @Id",
            new { Id = teilnehmerId });
    }

    public async Task<int> GetOderErstelleTeilnehmerIdFuerTrainerAsync(Trainer trainer)
    {
        using var db = CreateConnection();
        var existierender = await db.QueryFirstOrDefaultAsync<Teilnehmer>(
            "SELECT * FROM Teilnehmer WHERE Barcode = @Barcode",
            new { Barcode = trainer.Barcode });

        if (existierender != null)
            return existierender.Id;

        return await db.ExecuteScalarAsync<int>(@"
            INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
            VALUES (@Vorname, @Nachname, @Barcode, 'regulaer');
            SELECT last_insert_rowid();",
            new { trainer.Vorname, trainer.Nachname, trainer.Barcode });
    }

    // === KURSE ===

    // Sortierung: Montag zuerst ... Sonntag, innerhalb eines Tages nach Uhrzeit
    private const string KursSortierung = @"
        ORDER BY CASE Wochentag
                     WHEN 'Montag' THEN 1 WHEN 'Dienstag' THEN 2 WHEN 'Mittwoch' THEN 3
                     WHEN 'Donnerstag' THEN 4 WHEN 'Freitag' THEN 5 WHEN 'Samstag' THEN 6
                     WHEN 'Sonntag' THEN 7 ELSE 8 END,
                 Uhrzeit, Bezeichnung";

    public async Task<IEnumerable<Kurs>> GetAlleKurseAsync(bool nurAktive = true)
    {
        using var db = CreateConnection();
        string sql = nurAktive
            ? "SELECT * FROM Kurs WHERE Aktiv = 1" + KursSortierung
            : "SELECT * FROM Kurs" + KursSortierung;
        return await db.QueryAsync<Kurs>(sql);
    }

    public async Task<Kurs?> GetKursByIdAsync(int id)
    {
        using var db = CreateConnection();
        return await db.QueryFirstOrDefaultAsync<Kurs>(
            "SELECT * FROM Kurs WHERE Id = @Id", new { Id = id });
    }

    public async Task<int> KursAnlegenAsync(Kurs kurs)
    {
        using var db = CreateConnection();
        return await db.ExecuteScalarAsync<int>(@"
            INSERT INTO Kurs (Bezeichnung, Sportart, Zielgruppe, Wochentag, Uhrzeit, EndeUhrzeit,
                              ZusatzbeitragErforderlich, ZusatzbeitragBezeichnung, Aufnahmestopp, MaxTrainer)
            VALUES (@Bezeichnung, @Sportart, @Zielgruppe, @Wochentag, @Uhrzeit, @EndeUhrzeit,
                    @ZusatzbeitragErforderlich, @ZusatzbeitragBezeichnung, @Aufnahmestopp, @MaxTrainer);
            SELECT last_insert_rowid();", kurs);
    }

    public async Task KursAktualisierenAsync(Kurs kurs)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(@"
            UPDATE Kurs
            SET Bezeichnung = @Bezeichnung, Sportart = @Sportart, Zielgruppe = @Zielgruppe,
                Wochentag = @Wochentag, Uhrzeit = @Uhrzeit, EndeUhrzeit = @EndeUhrzeit,
                ZusatzbeitragErforderlich = @ZusatzbeitragErforderlich,
                ZusatzbeitragBezeichnung = @ZusatzbeitragBezeichnung,
                Aufnahmestopp = @Aufnahmestopp, MaxTrainer = @MaxTrainer, Aktiv = @Aktiv
            WHERE Id = @Id", kurs);
    }

    // === TRAININGSEINHEITEN ===

    /// <summary>
    /// Startet die Einheit für diesen Kurs und Tag - oder setzt die vorhandene fort.
    /// Pro Kurs und Tag gibt es genau eine Einheit (zusätzlich per UNIQUE-Index abgesichert).
    /// So wird ein Trainer nach einem Absturz nicht doppelt abgerechnet.
    /// </summary>
    public async Task<EinheitStartErgebnis> TrainingseinheitStartenOderFortsetzenAsync(
        int kursId, int trainerId, int maxTrainer)
    {
        using var db = CreateConnection();
        using var transaction = db.BeginTransaction();

        try
        {
            string heute = DateTime.Now.ToString("yyyy-MM-dd");
            string jetzt = DateTime.Now.ToString("HH:mm");

            const string einheitSql = @"
                SELECT te.*, k.Bezeichnung AS KursBezeichnung
                FROM Trainingseinheit te
                JOIN Kurs k ON te.KursId = k.Id
                WHERE te.KursId = @KursId AND te.Datum = @Datum";

            var einheit = await db.QueryFirstOrDefaultAsync<Trainingseinheit>(
                einheitSql, new { KursId = kursId, Datum = heute }, transaction);

            // Fall 1: Für heute gibt es noch keine Einheit -> neu anlegen
            if (einheit == null)
            {
                int neueId = await db.ExecuteScalarAsync<int>(@"
                    INSERT INTO Trainingseinheit (KursId, Datum, StartUhrzeit)
                    VALUES (@KursId, @Datum, @StartUhrzeit);
                    SELECT last_insert_rowid();",
                    new { KursId = kursId, Datum = heute, StartUhrzeit = jetzt },
                    transaction);

                await db.ExecuteAsync(@"
                    INSERT INTO TrainerAnwesenheit (TrainingseinheitId, TrainerId, CheckinUhrzeit)
                    VALUES (@EinheitId, @TrainerId, @Uhrzeit)",
                    new { EinheitId = neueId, TrainerId = trainerId, Uhrzeit = jetzt },
                    transaction);

                var neu = await db.QueryFirstAsync<Trainingseinheit>(
                    einheitSql, new { KursId = kursId, Datum = heute }, transaction);

                transaction.Commit();
                return new EinheitStartErgebnis(EinheitStartArt.Neu, neu);
            }

            // Fall 2: Die Einheit gibt es schon -> Trainer ergänzen, falls er noch fehlt
            int trainerEintraege = await db.ExecuteScalarAsync<int>(@"
                SELECT COUNT(*) FROM TrainerAnwesenheit
                WHERE TrainingseinheitId = @EinheitId AND TrainerId = @TrainerId",
                new { EinheitId = einheit.Id, TrainerId = trainerId },
                transaction);

            if (trainerEintraege == 0)
            {
                int anzahlTrainer = await db.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM TrainerAnwesenheit WHERE TrainingseinheitId = @EinheitId",
                    new { EinheitId = einheit.Id },
                    transaction);

                if (anzahlTrainer >= maxTrainer)
                {
                    transaction.Rollback();
                    return new EinheitStartErgebnis(EinheitStartArt.TrainerLimitErreicht, einheit);
                }

                await db.ExecuteAsync(@"
                    INSERT INTO TrainerAnwesenheit (TrainingseinheitId, TrainerId, CheckinUhrzeit)
                    VALUES (@EinheitId, @TrainerId, @Uhrzeit)",
                    new { EinheitId = einheit.Id, TrainerId = trainerId, Uhrzeit = jetzt },
                    transaction);
            }

            // War die Einheit schon beendet? Dann wieder öffnen.
            bool warBeendet = !string.IsNullOrEmpty(einheit.EndeUhrzeit);
            if (warBeendet)
            {
                await db.ExecuteAsync(
                    "UPDATE Trainingseinheit SET EndeUhrzeit = NULL WHERE Id = @Id",
                    new { Id = einheit.Id },
                    transaction);
                einheit.EndeUhrzeit = null;
            }

            transaction.Commit();
            return new EinheitStartErgebnis(
                warBeendet ? EinheitStartArt.WiedergeoeffnetNachEnde : EinheitStartArt.Fortgesetzt,
                einheit);
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task TrainingseinheitBeendenAsync(int einheitId)
    {
        using var db = CreateConnection();
        string now = DateTime.Now.ToString("HH:mm");
        await db.ExecuteAsync(
            "UPDATE Trainingseinheit SET EndeUhrzeit = @Ende WHERE Id = @Id",
            new { Ende = now, Id = einheitId });
    }

    public async Task<Trainingseinheit?> GetTrainingseinheitByIdAsync(int id)
    {
        using var db = CreateConnection();
        return await db.QueryFirstOrDefaultAsync<Trainingseinheit>(@"
            SELECT te.*, k.Bezeichnung AS KursBezeichnung
            FROM Trainingseinheit te
            JOIN Kurs k ON te.KursId = k.Id
            WHERE te.Id = @Id", new { Id = id });
    }

    // === ANWESENHEIT ===

    public async Task<bool> IstTeilnehmerBereitsEingechecktAsync(int einheitId, int teilnehmerId)
    {
        using var db = CreateConnection();
        int count = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM TeilnehmerAnwesenheit WHERE TrainingseinheitId = @EinheitId AND TeilnehmerId = @TeilnehmerId",
            new { EinheitId = einheitId, TeilnehmerId = teilnehmerId });
        return count > 0;
    }

    public async Task<bool> IstTrainerBereitsZugeordnetAsync(int einheitId, int trainerId)
    {
        using var db = CreateConnection();
        int count = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM TrainerAnwesenheit WHERE TrainingseinheitId = @EinheitId AND TrainerId = @TrainerId",
            new { EinheitId = einheitId, TrainerId = trainerId });
        return count > 0;
    }

    public async Task TeilnehmerEincheckenAsync(int einheitId, int teilnehmerId, bool istTrainerAlsTeilnehmer = false, bool? hatZusatzbeitrag = null)
    {
        using var db = CreateConnection();
        string now = DateTime.Now.ToString("HH:mm");
        await db.ExecuteAsync(@"
            INSERT INTO TeilnehmerAnwesenheit (TrainingseinheitId, TeilnehmerId, CheckinUhrzeit, IstTrainerAlsTeilnehmer, HatZusatzbeitrag)
            VALUES (@EinheitId, @TeilnehmerId, @Uhrzeit, @IstTrainer, @HatZusatzbeitrag)",
            new
            {
                EinheitId = einheitId,
                TeilnehmerId = teilnehmerId,
                Uhrzeit = now,
                IstTrainer = istTrainerAlsTeilnehmer ? 1 : 0,
                HatZusatzbeitrag = hatZusatzbeitrag.HasValue ? (hatZusatzbeitrag.Value ? 1 : 0) : (int?)null
            });
    }

    public async Task TrainerHinzufuegenAsync(int einheitId, int trainerId)
    {
        using var db = CreateConnection();
        string now = DateTime.Now.ToString("HH:mm");
        await db.ExecuteAsync(@"
            INSERT INTO TrainerAnwesenheit (TrainingseinheitId, TrainerId, CheckinUhrzeit)
            VALUES (@EinheitId, @TrainerId, @Uhrzeit)",
            new { EinheitId = einheitId, TrainerId = trainerId, Uhrzeit = now });
    }

    public async Task<IEnumerable<TeilnehmerAnwesenheit>> GetTeilnehmerAnwesenheitAsync(int einheitId)
    {
        using var db = CreateConnection();
        return await db.QueryAsync<TeilnehmerAnwesenheit>(@"
            SELECT ta.*, t.Vorname, t.Nachname, t.AusweisTyp, t.SchnupperAnzahl, t.SchnupperMax
            FROM TeilnehmerAnwesenheit ta
            JOIN Teilnehmer t ON ta.TeilnehmerId = t.Id
            WHERE ta.TrainingseinheitId = @EinheitId
            ORDER BY ta.Id",
            new { EinheitId = einheitId });
    }

    public async Task<IEnumerable<TrainerAnwesenheit>> GetTrainerAnwesenheitAsync(int einheitId)
    {
        using var db = CreateConnection();
        return await db.QueryAsync<TrainerAnwesenheit>(@"
            SELECT ta.*, (tr.Nachname || ', ' || tr.Vorname) AS TrainerName
            FROM TrainerAnwesenheit ta
            JOIN Trainer tr ON ta.TrainerId = tr.Id
            WHERE ta.TrainingseinheitId = @EinheitId
            ORDER BY ta.Id",
            new { EinheitId = einheitId });
    }

    public async Task<int> GetTeilnehmerAnzahlAsync(int einheitId)
    {
        using var db = CreateConnection();
        return await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM TeilnehmerAnwesenheit WHERE TrainingseinheitId = @EinheitId",
            new { EinheitId = einheitId });
    }

    // === MITGLIEDSCHAFT ===

    public async Task<bool> HatMitgliedschaftAsync(int teilnehmerId, string sportart)
    {
        using var db = CreateConnection();
        int count = await db.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM TeilnehmerMitgliedschaft 
            WHERE TeilnehmerId = @TeilnehmerId AND Sportart = @Sportart",
            new { TeilnehmerId = teilnehmerId, Sportart = sportart });
        return count > 0;
    }

    // === EINSTELLUNGEN ===

    public async Task<string?> GetEinstellungAsync(string schluessel)
    {
        using var db = CreateConnection();
        return await db.ExecuteScalarAsync<string?>(
            "SELECT Wert FROM Einstellungen WHERE Schluessel = @Schluessel",
            new { Schluessel = schluessel });
    }

    public async Task SetEinstellungAsync(string schluessel, string wert)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(@"
            INSERT INTO Einstellungen (Schluessel, Wert) VALUES (@Schluessel, @Wert)
            ON CONFLICT(Schluessel) DO UPDATE SET Wert = @Wert",
            new { Schluessel = schluessel, Wert = wert });
    }

    // === PROTOKOLL ===

    public async Task ProtokollierenAsync(string aktion, string? details = null, string? personTyp = null, int? personId = null)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(@"
            INSERT INTO Protokoll (Aktion, Details, PersonTyp, PersonId)
            VALUES (@Aktion, @Details, @PersonTyp, @PersonId)",
            new { Aktion = aktion, Details = details, PersonTyp = personTyp, PersonId = personId });
    }

    // === STATISTIK ===

    public async Task<IEnumerable<TrainerEinheitEintrag>> GetTrainerEinheitenAsync(string vonDatum, string bisDatum, int? trainerId = null, int? kursId = null)
    {
        using var db = CreateConnection();
        string sql = @"
            SELECT tr.Id AS TrainerId,
                   (tr.Nachname || ', ' || tr.Vorname) AS TrainerName,
                   k.Bezeichnung AS Kurs,
                   te.Datum,
                   ta.CheckinUhrzeit AS Uhrzeit
            FROM TrainerAnwesenheit ta
            JOIN Trainer tr ON ta.TrainerId = tr.Id
            JOIN Trainingseinheit te ON ta.TrainingseinheitId = te.Id
            JOIN Kurs k ON te.KursId = k.Id
            WHERE te.Datum >= @Von AND te.Datum <= @Bis";

        if (trainerId.HasValue)
            sql += " AND tr.Id = @TrainerId";
        if (kursId.HasValue)
            sql += " AND k.Id = @KursId";

        sql += " ORDER BY te.Datum DESC, ta.CheckinUhrzeit DESC";

        var rohdaten = await db.QueryAsync<dynamic>(sql, new { Von = vonDatum, Bis = bisDatum, TrainerId = trainerId, KursId = kursId });

        return rohdaten.Select(r => new TrainerEinheitEintrag
        {
            TrainerId = (int)(long)r.TrainerId,
            TrainerName = (string)r.TrainerName,
            Kurs = (string)r.Kurs,
            Datum = FormatDatum((string)r.Datum),
            Uhrzeit = (string)r.Uhrzeit + " Uhr"
        });
    }

    public async Task<IEnumerable<TeilnehmerBesuchEintrag>> GetTeilnehmerBesucheAsync(string vonDatum, string bisDatum, int? kursId = null, int? teilnehmerId = null)
    {
        using var db = CreateConnection();
        string sql = @"
            SELECT t.Id AS TeilnehmerId,
                   (t.Nachname || ', ' || t.Vorname) AS TeilnehmerName,
                   k.Bezeichnung AS Kurs,
                   te.Datum,
                   ta.CheckinUhrzeit AS Uhrzeit
            FROM TeilnehmerAnwesenheit ta
            JOIN Teilnehmer t ON ta.TeilnehmerId = t.Id
            JOIN Trainingseinheit te ON ta.TrainingseinheitId = te.Id
            JOIN Kurs k ON te.KursId = k.Id
            WHERE te.Datum >= @Von AND te.Datum <= @Bis";

        if (kursId.HasValue)
            sql += " AND k.Id = @KursId";
        if (teilnehmerId.HasValue)
            sql += " AND t.Id = @TeilnehmerId";

        sql += " ORDER BY te.Datum DESC, ta.CheckinUhrzeit DESC";

        var rohdaten = await db.QueryAsync<dynamic>(sql, new { Von = vonDatum, Bis = bisDatum, KursId = kursId, TeilnehmerId = teilnehmerId });

        return rohdaten.Select(r => new TeilnehmerBesuchEintrag
        {
            TeilnehmerId = (int)(long)r.TeilnehmerId,
            TeilnehmerName = (string)r.TeilnehmerName,
            Kurs = (string)r.Kurs,
            Datum = FormatDatum((string)r.Datum),
            Uhrzeit = (string)r.Uhrzeit + " Uhr"
        });
    }

    public async Task<IEnumerable<KursAuslastungEintrag>> GetKursAuslastungAsync(string vonDatum, string bisDatum)
    {
        using var db = CreateConnection();
        var rohdaten = await db.QueryAsync<dynamic>(@"
            SELECT k.Bezeichnung AS Kurs,
                   COUNT(DISTINCT te.Id) AS AnzahlEinheiten,
                   CAST(COUNT(ta.Id) AS REAL) / MAX(COUNT(DISTINCT te.Id), 1) AS DurchschnittTeilnehmer,
                   COALESCE(MIN(sub.TnCount), 0) AS MinTeilnehmer,
                   COALESCE(MAX(sub.TnCount), 0) AS MaxTeilnehmer
            FROM Kurs k
            JOIN Trainingseinheit te ON te.KursId = k.Id
            LEFT JOIN TeilnehmerAnwesenheit ta ON ta.TrainingseinheitId = te.Id
            LEFT JOIN (
                SELECT TrainingseinheitId, COUNT(*) AS TnCount
                FROM TeilnehmerAnwesenheit
                GROUP BY TrainingseinheitId
            ) sub ON sub.TrainingseinheitId = te.Id
            WHERE te.Datum >= @Von AND te.Datum <= @Bis
            GROUP BY k.Id
            ORDER BY k.Bezeichnung",
            new { Von = vonDatum, Bis = bisDatum });

        return rohdaten.Select(r => new KursAuslastungEintrag
        {
            Kurs = (string)r.Kurs,
            AnzahlEinheiten = (int)(long)r.AnzahlEinheiten,
            DurchschnittTeilnehmer = Math.Round((double)r.DurchschnittTeilnehmer, 2),
            MinTeilnehmer = (int)(long)r.MinTeilnehmer,
            MaxTeilnehmer = (int)(long)r.MaxTeilnehmer
        });
    }

    private static string FormatDatum(string isoDatum)
    {
        if (DateTime.TryParse(isoDatum, out var dt))
            return dt.ToString("dd.MM.yyyy");
        return isoDatum;
    }
}