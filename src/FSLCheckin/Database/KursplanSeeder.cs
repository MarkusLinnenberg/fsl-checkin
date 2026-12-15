using Dapper;
using Microsoft.Data.Sqlite;

namespace FSLCheckin.Database;

/// <summary>
/// Legt beim ersten Start den Kursplan des Vereins an (Sportangebot ab 09.11.2026).
/// Es passiert nichts, wenn schon Kurse existieren - danach pflegt der Admin die Kurse selbst.
/// </summary>
public static class KursplanSeeder
{
    // Eine Zeile des Kursplans. Zeiten im Format HH:mm.
    private sealed record KursDaten(
        string Bezeichnung,
        string Sportart,
        string? Zielgruppe,
        string Tag,
        string Von,
        string Bis,
        bool Zusatzbeitrag = false,
        string? ZusatzbeitragName = null,
        bool Aufnahmestopp = false,
        int MaxTrainer = 2);

    private static readonly KursDaten[] Kurse =
    {
        // ---- Montag ----
        new("Zumba Kids jr.", "Zumba", "4–6 Jahre", "Montag", "14:30", "15:20"),
        new("Zumba Kids", "Zumba", "7–11 Jahre", "Montag", "15:30", "16:30"),
        new("Bodystyling", "Fitness", null, "Montag", "18:15", "19:05"),
        new("Step-Aerobic", "Fitness", null, "Montag", "19:10", "20:00"),

        // ---- Dienstag ----
        new("Yoga", "Yoga", null, "Dienstag", "08:30", "10:00"),
        new("Modern Jazz Kids", "Tanz", "7–9 Jahre", "Dienstag", "17:00", "17:50"),
        new("Jazz Dance Fit", "Tanz", "Jugendliche ab 14 J. und Erwachsene", "Dienstag", "18:00", "19:00"),
        new("Wassergymnastik", "Gymnastik", null, "Dienstag", "19:00", "19:45", Aufnahmestopp: true),
        new("Zumba", "Zumba", null, "Dienstag", "19:10", "20:10"),
        new("Männerfitness", "Fitness", null, "Dienstag", "20:15", "21:45"),

        // ---- Mittwoch ----
        new("Eltern-Kind-Turnen 3–4,5 Jahre (Mi)", "Turnen", "3–4,5 Jahre", "Mittwoch", "14:30", "15:30"),
        new("Kinderturnen 4–5 Jahre", "Turnen", "4–5 Jahre", "Mittwoch", "15:40", "16:40"),
        new("Kinderturnen 6–9 Jahre", "Turnen", "6–9 Jahre", "Mittwoch", "16:50", "17:50", Aufnahmestopp: true),
        new("Fitness-Mix", "Fitness", null, "Mittwoch", "18:00", "19:00"),
        new("Wirbelsäulengymnastik", "Gymnastik", null, "Mittwoch", "19:10", "20:10", Aufnahmestopp: true),
        new("Basketball", "Basketball", null, "Mittwoch", "20:20", "22:00"),

        // ---- Donnerstag ----
        new("Bewegt in den Tag", "Gymnastik", null, "Donnerstag", "10:35", "11:35"),
        new("Tischtennis", "Tischtennis", "Kinder, Jugendliche, Erwachsene", "Donnerstag", "17:15", "18:15"),
        // Judo: zwei Gruppen (Anfänger/Fortgeschrittene), aber ein Kurs und eine Abrechnung
        new("Judo", "Judo", "Anfänger ab 7 J., Fortgeschrittene ab 10 J.", "Donnerstag", "17:30", "19:00",
            Zusatzbeitrag: true, ZusatzbeitragName: "Judo", MaxTrainer: 3),
        new("Volleyball", "Volleyball", "Jugendliche und Erwachsene", "Donnerstag", "19:30", "21:00"),

        // ---- Freitag ----
        new("Eltern-Kind-Turnen 1,5–3 Jahre", "Turnen", "1,5–3 Jahre", "Freitag", "14:30", "15:45"),
        new("Eltern-Kind-Turnen 3–4,5 Jahre (Fr)", "Turnen", "3–4,5 Jahre", "Freitag", "15:45", "16:45"),
        new("Gymnastik für Seniorinnen", "Gymnastik", null, "Freitag", "17:00", "17:50"),
        new("Fitnesscocktail", "Fitness", null, "Freitag", "18:00", "19:00"),
        new("Pilates", "Pilates", null, "Freitag", "19:10", "20:10"),
        new("Drums alive", "Fitness", null, "Freitag", "20:15", "21:15"),
    };

    public static void Seed(SqliteConnection connection)
    {
        int vorhanden = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Kurs;");
        if (vorhanden > 0)
            return;

        using var transaction = connection.BeginTransaction();

        foreach (var k in Kurse)
        {
            connection.Execute(@"
                INSERT INTO Kurs (Bezeichnung, Sportart, Zielgruppe, Wochentag, Uhrzeit, EndeUhrzeit,
                                  ZusatzbeitragErforderlich, ZusatzbeitragBezeichnung, Aufnahmestopp, MaxTrainer)
                VALUES (@Bezeichnung, @Sportart, @Zielgruppe, @Tag, @Von, @Bis,
                        @Zusatz, @ZusatzName, @Stopp, @MaxTrainer);",
                new
                {
                    k.Bezeichnung,
                    k.Sportart,
                    k.Zielgruppe,
                    k.Tag,
                    k.Von,
                    k.Bis,
                    Zusatz = k.Zusatzbeitrag ? 1 : 0,
                    ZusatzName = k.ZusatzbeitragName,
                    Stopp = k.Aufnahmestopp ? 1 : 0,
                    k.MaxTrainer
                },
                transaction);
        }

        transaction.Commit();
    }
}