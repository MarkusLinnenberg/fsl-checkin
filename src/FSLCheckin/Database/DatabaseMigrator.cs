using Dapper;
using Microsoft.Data.Sqlite;

namespace FSLCheckin.Database;

/// <summary>
/// Bringt eine bereits vorhandene Datenbank auf den aktuellen Stand (fehlende Spalten ergänzen).
/// Jeder Schritt prüft selbst, ob er schon erledigt ist - die Methode darf beliebig oft laufen.
/// </summary>
public static class DatabaseMigrator
{
    public static void Migrate(SqliteConnection connection)
    {
        // Kurs: Kursende laut Plan (Abrechnung), Aufnahmestopp, max. Trainer pro Kurs
        SpalteErgaenzen(connection, "Kurs", "EndeUhrzeit", "TEXT");
        SpalteErgaenzen(connection, "Kurs", "Aufnahmestopp", "INTEGER NOT NULL DEFAULT 0");
        SpalteErgaenzen(connection, "Kurs", "MaxTrainer", "INTEGER NOT NULL DEFAULT 2");
    }

    private static void SpalteErgaenzen(SqliteConnection connection, string tabelle, string spalte, string definition)
    {
        var vorhanden = connection.Query<string>($"SELECT name FROM pragma_table_info('{tabelle}');");
        if (vorhanden.Contains(spalte, StringComparer.OrdinalIgnoreCase))
            return;

        connection.Execute($"ALTER TABLE {tabelle} ADD COLUMN {spalte} {definition};");
    }
}