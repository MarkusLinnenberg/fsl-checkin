using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace FSLCheckin.Helpers;

/// <summary>Speicherort der Datenbank und woher diese Angabe stammt.</summary>
public sealed record DatabaseLocation(string FilePath, string Source);

/// <summary>
/// Ermittelt, wo die Datenbank liegt. Reihenfolge:
/// 1. Umgebungsvariable FSL_CHECKIN_DB (Entwicklung/Tests)
/// 2. settings.json im App-Ordner, Feld DatabasePath (vom Admin festgelegt)
/// 3. Standardpfad im Benutzerprofil (immer beschreibbar, keine Admin-Rechte nötig)
/// </summary>
public static class DatabasePathProvider
{
    public const string EnvVariable = "FSL_CHECKIN_DB";

    /// <summary>
    /// True, wenn das Programm mit "--demo" gestartet wurde: eigene Datenbank mit Beispieldaten.
    /// Die echte Datenbank wird dabei nie angefasst. Wird in Program.Main gesetzt.
    /// </summary>
    public static bool DemoModus { get; set; }

    /// <summary>Dateiname der Demo-Datenbank.</summary>
    public const string DemoDbFileName = "fsl-checkin-demo.db";

#if DEBUG
    // Entwicklung: eigene Datei, damit Testdaten nie in der Vereins-DB landen
    public const string DbFileName = "fsl-checkin-dev.db";
#else
    public const string DbFileName = "fsl-checkin.db";
#endif

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Windows: %LOCALAPPDATA%\FSL-Checkin</summary>
    public static string AppDataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FSL-Checkin");

    public static string SettingsFile => Path.Combine(AppDataFolder, "settings.json");

    /// <summary>
    /// Ermittelt den Speicherort der Datenbank.
    /// Wirft eine Exception mit verständlicher Meldung, wenn settings.json defekt ist.
    /// </summary>
    public static DatabaseLocation Resolve()
    {
        // Demo-Modus hat Vorrang vor allem anderen: niemals die echte Datenbank verwenden
        if (DemoModus)
            return new DatabaseLocation(Path.Combine(AppDataFolder, DemoDbFileName), "Demo-Modus (--demo)");
        string? fromEnv = Environment.GetEnvironmentVariable(EnvVariable);
        if (!string.IsNullOrWhiteSpace(fromEnv))
            return new DatabaseLocation(Path.GetFullPath(fromEnv.Trim()), "Umgebungsvariable " + EnvVariable);

        string? fromSettings = LoadSettings()?.DatabasePath;
        if (!string.IsNullOrWhiteSpace(fromSettings))
            return new DatabaseLocation(Path.GetFullPath(fromSettings.Trim()), "settings.json");

        return new DatabaseLocation(Path.Combine(AppDataFolder, DbFileName), "Standardpfad");
    }

    /// <summary>
    /// Prüft, ob der Ordner existiert (wird sonst angelegt) und beschrieben werden kann.
    /// Rückgabe: null = alles in Ordnung, sonst eine Fehlermeldung.
    /// </summary>
    public static string? PruefeSchreibzugriff(string dbPath)
    {
        try
        {
            string? folder = Path.GetDirectoryName(dbPath);
            if (string.IsNullOrEmpty(folder))
                return "Der Speicherort der Datenbank ist ungültig.";

            Directory.CreateDirectory(folder);

            string testFile = Path.Combine(folder, ".schreibtest-" + Guid.NewGuid().ToString("N") + ".tmp");
            File.WriteAllText(testFile, "test");
            File.Delete(testFile);
            return null;
        }
        catch (Exception ex)
        {
            return "Auf den Speicherort der Datenbank kann nicht geschrieben werden. (" + ex.Message + ")";
        }
    }

    /// <summary>Verbindungsstring für Microsoft.Data.Sqlite (kommt auch mit Sonderzeichen im Pfad klar).</summary>
    public static string BuildConnectionString(string dbPath)
    {
        return new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();
    }

    private static AppSettings? LoadSettings()
    {
        if (!File.Exists(SettingsFile))
            return null;

        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile), JsonOptions);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Die Einstellungsdatei ist fehlerhaft: " + SettingsFile + " (" + ex.Message + ")");
        }
    }

    internal sealed class AppSettings
    {
        public string? DatabasePath { get; set; }
    }
}