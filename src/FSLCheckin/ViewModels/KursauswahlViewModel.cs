using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Models;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels;

/// <summary>
/// ViewModel für die Kursauswahl nach dem Trainer-Login.
/// </summary>
public partial class KursauswahlViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;
    private readonly Trainer _angemeldeterTrainer;

    public ObservableCollection<Kurs> Kurse { get; } = new();

    [ObservableProperty]
    private Kurs? _ausgewaehlterKurs;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public string TrainerName => _angemeldeterTrainer.VollerName;

    public KursauswahlViewModel(IDatabaseService databaseService, Action<ViewModelBase> navigateTo, Trainer trainer)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
        _angemeldeterTrainer = trainer;
        _ = KurseLadenAsync();
    }

    private async Task KurseLadenAsync()
    {
        try
        {
            var kurse = await _databaseService.GetAlleKurseAsync(nurAktive: true);
            Kurse.Clear();
            foreach (var kurs in kurse)
                Kurse.Add(kurs);

            if (Kurse.Count == 0)
                StatusMessage = "⚠️ Keine Kurse vorhanden. Bitte im Admin-Bereich anlegen.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler beim Laden: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task KursStarten()
    {
        if (AusgewaehlterKurs == null)
        {
            StatusMessage = "⚠️ Bitte zuerst einen Kurs auswählen.";
            return;
        }

        try
        {
            var kurs = AusgewaehlterKurs;

            // Maximale Trainerzahl gilt pro Kurs (Judo 3, sonst 2)
            int maxTrainer = kurs.MaxTrainer > 0 ? kurs.MaxTrainer : 2;

            // Neue Einheit starten - oder die von heute fortsetzen (z. B. nach einem Absturz)
            var ergebnis = await _databaseService.TrainingseinheitStartenOderFortsetzenAsync(
                kurs.Id, _angemeldeterTrainer.Id, maxTrainer);

            if (ergebnis.Art == EinheitStartArt.TrainerLimitErreicht)
            {
                StatusMessage = $"⚠️ Bei „{kurs.Bezeichnung}“ sind heute schon {maxTrainer} Trainer eingetragen. " +
                                "Es können keine weiteren hinzugefügt werden.";
                return;
            }

            string aktion = ergebnis.Art == EinheitStartArt.Neu ? "Kurs gestartet" : "Kurs fortgesetzt";
            await _databaseService.ProtokollierenAsync(
                aktion,
                $"Kurs: {kurs.Bezeichnung}, Einheit-ID: {ergebnis.Einheit.Id}",
                "Trainer",
                _angemeldeterTrainer.Id);

            // → Navigation zur aktiven Einheit
            _navigateTo(new AktiveEinheitViewModel(
                _databaseService, _navigateTo, _angemeldeterTrainer,
                ergebnis.Einheit, kurs, ergebnis.Art));
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler beim Starten: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Abmelden()
    {
        _navigateTo(new LoginViewModel(_databaseService, _navigateTo));
    }
}