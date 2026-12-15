using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Models;
using FSLCheckin.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FSLCheckin.ViewModels;

/// <summary>
/// Zusammenfassung nach "Kurs beenden". Löst die Datensicherung nach Kursende aus.
/// </summary>
public partial class ZusammenfassungViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;
    private readonly Trainer _angemeldeterTrainer;

    public string KursBezeichnung { get; }
    public string Datum { get; }
    public string Zeitraum { get; }
    public string TrainerNamen { get; }
    public int TeilnehmerAnzahl { get; }

    /// <summary>Ergebnis der automatischen Datensicherung nach Kursende.</summary>
    [ObservableProperty]
    private string _sicherungsHinweis = string.Empty;

    public ZusammenfassungViewModel(
        IDatabaseService databaseService,
        Action<ViewModelBase> navigateTo,
        Trainer trainer,
        Kurs kurs,
        int teilnehmerAnzahl,
        string startUhrzeit,
        string trainerNamen)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
        _angemeldeterTrainer = trainer;

        KursBezeichnung = kurs.Bezeichnung;
        Datum = DateTime.Now.ToString("dd.MM.yyyy");
        Zeitraum = $"{startUhrzeit} – {DateTime.Now:HH:mm}";
        TrainerNamen = trainerNamen;
        TeilnehmerAnzahl = teilnehmerAnzahl;

        // Datensicherung nach dem Kurs (im Hintergrund, das Ergebnis erscheint auf dem Bildschirm)
        _ = SicherungDurchfuehrenAsync();
    }

    private async Task SicherungDurchfuehrenAsync()
    {
        try
        {
            var backup = App.Services?.GetService<IBackupService>();
            if (backup == null)
                return;

            SicherungsHinweis = "💾 Datensicherung läuft …";
            var ergebnis = await backup.SichernAsync(BackupAnlass.Kursende);
            SicherungsHinweis = ergebnis.Zusammenfassung;
        }
        catch (Exception)
        {
            SicherungsHinweis = "⚠️ Die Datensicherung konnte nicht abgeschlossen werden.";
        }
    }

    /// <summary>Gleicher Trainer startet einen neuen Kurs.</summary>
    [RelayCommand]
    private void NeuenKursStarten()
    {
        _navigateTo(new KursauswahlViewModel(_databaseService, _navigateTo, _angemeldeterTrainer));
    }

    /// <summary>Anderer Trainer übernimmt → zurück zum Login.</summary>
    [RelayCommand]
    private void TrainerWechseln()
    {
        _navigateTo(new LoginViewModel(_databaseService, _navigateTo));
    }

    /// <summary>
    /// Programm sauber beenden: löst die Sicherung beim Programmende aus
    /// und schließt die Datenbank ordnungsgemäß.
    /// </summary>
    [RelayCommand]
    private void ProgrammSchliessen()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
        else
            Environment.Exit(0);
    }
}