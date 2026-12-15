using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using FSLCheckin.Database;
using FSLCheckin.Helpers;
using FSLCheckin.Services;
using FSLCheckin.ViewModels;
using FSLCheckin.Views;

namespace FSLCheckin;

public partial class App : Application
{
    public static ServiceProvider? Services { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string dbPfad = "(unbekannt)";
            string quelle = "unbekannt";
            string? fehler;

            try
            {
                var ort = DatabasePathProvider.Resolve();
                dbPfad = ort.FilePath;
                quelle = ort.Source;
                fehler = DatenbankVorbereiten(dbPfad);
            }
            catch (Exception ex)
            {
                fehler = ex.Message;
            }

            if (fehler == null)
            {
                string connectionString = DatabasePathProvider.BuildConnectionString(dbPfad);
                var backupService = new BackupService(dbPfad, connectionString);

                // DI konfigurieren
                var serviceCollection = new ServiceCollection();
                serviceCollection.AddSingleton<IDatabaseService>(new DatabaseService(connectionString));
                serviceCollection.AddSingleton<IBackupService>(backupService);
                Services = serviceCollection.BuildServiceProvider();

                desktop.MainWindow = new MainWindow
                {
                    DataContext = new MainWindowViewModel(Services.GetRequiredService<IDatabaseService>())
                };

                // Datensicherung beim Programmstart (im Hintergrund, die Anmeldung wartet nicht darauf)
                _ = backupService.SichernAsync(BackupAnlass.Programmstart);

                // Beim Beenden: letzte Sicherung, danach alle Datenbankverbindungen sauber schließen
                desktop.Exit += (_, _) => ProgrammBeenden(backupService);
            }
            else
            {
                // Kein Absturz: verständliche Meldung statt unbehandelter Exception
                desktop.MainWindow = new StartFehlerWindow(fehler, dbPfad, quelle);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Sicherung beim Beenden und Datenbank sauber schließen. Hier darf nichts mehr schiefgehen.</summary>
    private static void ProgrammBeenden(IBackupService backupService)
    {
        try
        {
            // Höchstens 10 Sekunden warten, damit das Beenden nie hängen bleibt
            Task.Run(() => backupService.Sichern(BackupAnlass.Programmende)).Wait(TimeSpan.FromSeconds(10));
        }
        catch (Exception)
        {
            // beim Beenden ignorieren
        }
        finally
        {
            SqliteConnection.ClearAllPools();   // schließt die Verbindungen, die WAL-Datei wird zurückgeschrieben
        }
    }

    /// <summary>Prüft den Speicherort und legt die Datenbank an. Rückgabe: Fehlermeldung oder null.</summary>
    private static string? DatenbankVorbereiten(string dbPfad)
    {
        string? problem = DatabasePathProvider.PruefeSchreibzugriff(dbPfad);
        if (problem != null)
            return problem;

        try
        {
#if DEBUG
            bool mitTestdaten = true;   // Entwicklung: Beispieldaten
#else
            bool mitTestdaten = DatabasePathProvider.DemoModus;  // Echtbetrieb: leer, nur im Demo-Modus mit Beispieldaten
#endif
            DatabaseInitializer.Initialize(DatabasePathProvider.BuildConnectionString(dbPfad), mitTestdaten);
            return null;
        }
        catch (Exception ex)
        {
            return "Die Datenbank konnte nicht geöffnet werden. (" + ex.Message + ")";
        }
    }
}