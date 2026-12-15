using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Models;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels.Admin;

/// <summary>
/// ViewModel für die Teilnehmer-Verwaltung.
/// </summary>
public partial class TeilnehmerVerwaltungViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;

    public ObservableCollection<Teilnehmer> TeilnehmerListe { get; } = new();

    [ObservableProperty]
    private Teilnehmer? _ausgewaehlterTeilnehmer;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _suchText = string.Empty;

    // Formular
    [ObservableProperty]
    private bool _istFormularSichtbar = false;

    [ObservableProperty]
    private string _formularTitel = "Neuer Teilnehmer";

    [ObservableProperty]
    private string _formVorname = string.Empty;

    [ObservableProperty]
    private string _formNachname = string.Empty;

    [ObservableProperty]
    private string _formBarcode = string.Empty;

    [ObservableProperty]
    private string _formAusweisTyp = "regulaer";

    [ObservableProperty]
    private int _formSchnupperAnzahl = 0;

    [ObservableProperty]
    private int _formSchnupperMax = 3;

    public ObservableCollection<string> AusweisTypen { get; } = new() { "regulaer", "vorlaeufig", "schnupper" };

    private int? _bearbeitungsId = null;

    public TeilnehmerVerwaltungViewModel(IDatabaseService databaseService, Action<ViewModelBase> navigateTo)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
        _ = LadenAsync();
    }

    private async Task LadenAsync()
    {
        try
        {
            var teilnehmer = await _databaseService.GetAlleTeilnehmerAsync(nurAktive: false);
            TeilnehmerListe.Clear();
            foreach (var t in teilnehmer)
                TeilnehmerListe.Add(t);
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task Suchen()
    {
        try
        {
            string such = SuchText?.Trim() ?? "";
            if (string.IsNullOrEmpty(such))
            {
                await LadenAsync();
                return;
            }

            var ergebnisse = await _databaseService.SucheTeilnehmerAsync(such);
            TeilnehmerListe.Clear();
            foreach (var t in ergebnisse)
                TeilnehmerListe.Add(t);

            StatusMessage = $"{TeilnehmerListe.Count} Ergebnis(se) gefunden.";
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
        FormularTitel = "Neuer Teilnehmer";
        FormVorname = string.Empty;
        FormNachname = string.Empty;
        FormBarcode = string.Empty;
        FormAusweisTyp = "regulaer";
        FormSchnupperAnzahl = 0;
        FormSchnupperMax = 3;
        IstFormularSichtbar = true;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void Bearbeiten()
    {
        if (AusgewaehlterTeilnehmer == null)
        {
            StatusMessage = "⚠️ Bitte einen Teilnehmer auswählen.";
            return;
        }

        _bearbeitungsId = AusgewaehlterTeilnehmer.Id;
        FormularTitel = "Teilnehmer bearbeiten";
        FormVorname = AusgewaehlterTeilnehmer.Vorname;
        FormNachname = AusgewaehlterTeilnehmer.Nachname;
        FormBarcode = AusgewaehlterTeilnehmer.Barcode;
        FormAusweisTyp = AusgewaehlterTeilnehmer.AusweisTyp;
        FormSchnupperAnzahl = AusgewaehlterTeilnehmer.SchnupperAnzahl;
        FormSchnupperMax = AusgewaehlterTeilnehmer.SchnupperMax;
        IstFormularSichtbar = true;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private async Task Speichern()
    {
        if (string.IsNullOrWhiteSpace(FormVorname) || string.IsNullOrWhiteSpace(FormNachname) || string.IsNullOrWhiteSpace(FormBarcode))
        {
            StatusMessage = "⚠️ Vorname, Nachname und Barcode sind Pflichtfelder.";
            return;
        }

        try
        {
            if (_bearbeitungsId == null)
            {
                var teilnehmer = new Teilnehmer
                {
                    Vorname = FormVorname.Trim(),
                    Nachname = FormNachname.Trim(),
                    Barcode = FormBarcode.Trim(),
                    AusweisTyp = FormAusweisTyp,
                    SchnupperAnzahl = FormSchnupperAnzahl,
                    SchnupperMax = FormSchnupperMax
                };
                await _databaseService.TeilnehmerAnlegenAsync(teilnehmer);
                await _databaseService.ProtokollierenAsync("Teilnehmer angelegt", $"{teilnehmer.Vorname} {teilnehmer.Nachname}");
                StatusMessage = $"✅ {teilnehmer.VollerName} angelegt.";
            }
            else
            {
                var teilnehmer = await _databaseService.GetTeilnehmerByIdAsync(_bearbeitungsId.Value);
                if (teilnehmer == null) return;

                teilnehmer.Vorname = FormVorname.Trim();
                teilnehmer.Nachname = FormNachname.Trim();
                teilnehmer.Barcode = FormBarcode.Trim();
                teilnehmer.AusweisTyp = FormAusweisTyp;
                teilnehmer.SchnupperAnzahl = FormSchnupperAnzahl;
                teilnehmer.SchnupperMax = FormSchnupperMax;
                await _databaseService.TeilnehmerAktualisierenAsync(teilnehmer);
                await _databaseService.ProtokollierenAsync("Teilnehmer bearbeitet", $"{teilnehmer.Vorname} {teilnehmer.Nachname}");
                StatusMessage = $"✅ {teilnehmer.VollerName} aktualisiert.";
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
        if (AusgewaehlterTeilnehmer == null)
        {
            StatusMessage = "⚠️ Bitte einen Teilnehmer auswählen.";
            return;
        }

        try
        {
            AusgewaehlterTeilnehmer.Aktiv = !AusgewaehlterTeilnehmer.Aktiv;
            await _databaseService.TeilnehmerAktualisierenAsync(AusgewaehlterTeilnehmer);

            string aktion = AusgewaehlterTeilnehmer.Aktiv ? "aktiviert" : "deaktiviert";
            await _databaseService.ProtokollierenAsync($"Teilnehmer {aktion}", AusgewaehlterTeilnehmer.VollerName);
            StatusMessage = $"✅ {AusgewaehlterTeilnehmer.VollerName} {aktion}.";
            await LadenAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SchnupperZuruecksetzen()
    {
        if (AusgewaehlterTeilnehmer == null || !AusgewaehlterTeilnehmer.IstSchnupperkarte)
        {
            StatusMessage = "⚠️ Bitte eine Schnupperkarte auswählen.";
            return;
        }

        try
        {
            AusgewaehlterTeilnehmer.SchnupperAnzahl = 0;
            await _databaseService.TeilnehmerAktualisierenAsync(AusgewaehlterTeilnehmer);
            await _databaseService.ProtokollierenAsync("Schnupperkarte zurückgesetzt", $"{AusgewaehlterTeilnehmer.Barcode}");
            StatusMessage = $"✅ Schnupperkarte {AusgewaehlterTeilnehmer.Barcode} zurückgesetzt.";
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