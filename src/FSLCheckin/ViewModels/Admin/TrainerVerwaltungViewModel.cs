using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Models;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels.Admin;

/// <summary>
/// ViewModel für die Trainer-Verwaltung (Anlegen, Bearbeiten, Deaktivieren).
/// </summary>
public partial class TrainerVerwaltungViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;

    public ObservableCollection<Trainer> TrainerListe { get; } = new();

    [ObservableProperty]
    private Trainer? _ausgewaehlterTrainer;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    // Formular-Felder
    [ObservableProperty]
    private bool _istFormularSichtbar = false;

    [ObservableProperty]
    private string _formularTitel = "Neuer Trainer";

    [ObservableProperty]
    private string _formVorname = string.Empty;

    [ObservableProperty]
    private string _formNachname = string.Empty;

    [ObservableProperty]
    private string _formBarcode = string.Empty;

    private int? _bearbeitungsId = null;

    public TrainerVerwaltungViewModel(IDatabaseService databaseService, Action<ViewModelBase> navigateTo)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
        _ = LadenAsync();
    }

    private async Task LadenAsync()
    {
        try
        {
            var trainer = await _databaseService.GetAlleTrainerAsync(nurAktive: false);
            TrainerListe.Clear();
            foreach (var t in trainer)
                TrainerListe.Add(t);
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private void NeuAnlegen()
    {
        _bearbeitungsId = null;
        FormularTitel = "Neuer Trainer";
        FormVorname = string.Empty;
        FormNachname = string.Empty;
        FormBarcode = string.Empty;
        IstFormularSichtbar = true;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void Bearbeiten()
    {
        if (AusgewaehlterTrainer == null)
        {
            StatusMessage = "⚠️ Bitte einen Trainer auswählen.";
            return;
        }

        _bearbeitungsId = AusgewaehlterTrainer.Id;
        FormularTitel = "Trainer bearbeiten";
        FormVorname = AusgewaehlterTrainer.Vorname;
        FormNachname = AusgewaehlterTrainer.Nachname;
        FormBarcode = AusgewaehlterTrainer.Barcode;
        IstFormularSichtbar = true;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private async Task Speichern()
    {
        if (string.IsNullOrWhiteSpace(FormVorname) || string.IsNullOrWhiteSpace(FormNachname) || string.IsNullOrWhiteSpace(FormBarcode))
        {
            StatusMessage = "⚠️ Alle Felder müssen ausgefüllt sein.";
            return;
        }

        try
        {
            if (_bearbeitungsId == null)
            {
                // Neu anlegen
                var trainer = new Trainer
                {
                    Vorname = FormVorname.Trim(),
                    Nachname = FormNachname.Trim(),
                    Barcode = FormBarcode.Trim()
                };
                await _databaseService.TrainerAnlegenAsync(trainer);
                await _databaseService.ProtokollierenAsync("Trainer angelegt", $"{trainer.Vorname} {trainer.Nachname}");
                StatusMessage = $"✅ Trainer {trainer.VollerName} angelegt.";
            }
            else
            {
                // Bearbeiten
                var trainer = await _databaseService.GetTrainerByIdAsync(_bearbeitungsId.Value);
                if (trainer == null) return;

                trainer.Vorname = FormVorname.Trim();
                trainer.Nachname = FormNachname.Trim();
                trainer.Barcode = FormBarcode.Trim();
                await _databaseService.TrainerAktualisierenAsync(trainer);
                await _databaseService.ProtokollierenAsync("Trainer bearbeitet", $"{trainer.Vorname} {trainer.Nachname}");
                StatusMessage = $"✅ Trainer {trainer.VollerName} aktualisiert.";
            }

            IstFormularSichtbar = false;
            await LadenAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task AktivToggle()
    {
        if (AusgewaehlterTrainer == null)
        {
            StatusMessage = "⚠️ Bitte einen Trainer auswählen.";
            return;
        }

        try
        {
            AusgewaehlterTrainer.Aktiv = !AusgewaehlterTrainer.Aktiv;
            await _databaseService.TrainerAktualisierenAsync(AusgewaehlterTrainer);

            string aktion = AusgewaehlterTrainer.Aktiv ? "aktiviert" : "deaktiviert";
            await _databaseService.ProtokollierenAsync($"Trainer {aktion}", AusgewaehlterTrainer.VollerName);
            StatusMessage = $"✅ {AusgewaehlterTrainer.VollerName} {aktion}.";
            await LadenAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private void FormularAbbrechen()
    {
        IstFormularSichtbar = false;
    }

    [RelayCommand]
    private void Zurueck()
    {
        _navigateTo(new AdminMenuViewModel(_databaseService, _navigateTo));
    }
}