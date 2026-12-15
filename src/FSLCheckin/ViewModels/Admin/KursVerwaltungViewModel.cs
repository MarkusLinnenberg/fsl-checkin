using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Models;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels.Admin;

/// <summary>
/// ViewModel für die Kurs-Verwaltung (Kursplan, Aufnahmestopp, max. Trainer pro Kurs).
/// </summary>
public partial class KursVerwaltungViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;

    public ObservableCollection<Kurs> KursListe { get; } = new();

    [ObservableProperty] private Kurs? _ausgewaehlterKurs;
    [ObservableProperty] private string _statusMessage = string.Empty;

    // Formular
    [ObservableProperty] private bool _istFormularSichtbar = false;
    [ObservableProperty] private string _formularTitel = "Neuer Kurs";
    [ObservableProperty] private string _formBezeichnung = string.Empty;
    [ObservableProperty] private string _formSportart = string.Empty;
    [ObservableProperty] private string _formZielgruppe = string.Empty;
    [ObservableProperty] private string _formWochentag = string.Empty;
    [ObservableProperty] private string _formUhrzeit = string.Empty;
    [ObservableProperty] private string _formEndeUhrzeit = string.Empty;
    [ObservableProperty] private int _formMaxTrainer = 2;
    [ObservableProperty] private bool _formAufnahmestopp = false;
    [ObservableProperty] private bool _formZusatzbeitrag = false;
    [ObservableProperty] private string _formZusatzbeitragBezeichnung = string.Empty;
    [ObservableProperty] private string _formFehler = string.Empty;

    public ObservableCollection<string> Wochentage { get; } = new()
    {
        "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag", "Sonntag"
    };

    public ObservableCollection<int> MaxTrainerWerte { get; } = new() { 1, 2, 3, 4, 5, 6 };

    private int? _bearbeitungsId = null;

    public KursVerwaltungViewModel(IDatabaseService databaseService, Action<ViewModelBase> navigateTo)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
        _ = LadenAsync();
    }

    /// <summary>Lädt alle Kurse (sortiert nach Wochentag und Uhrzeit) und markiert optional einen davon.</summary>
    private async Task LadenAsync(int? auswahlId = null)
    {
        try
        {
            var kurse = await _databaseService.GetAlleKurseAsync(nurAktive: false);
            KursListe.Clear();
            foreach (var k in kurse)
                KursListe.Add(k);

            if (auswahlId != null)
                AusgewaehlterKurs = KursListe.FirstOrDefault(kurs => kurs.Id == auswahlId);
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
        FormularTitel = "Neuer Kurs";
        FormBezeichnung = string.Empty;
        FormSportart = string.Empty;
        FormZielgruppe = string.Empty;
        FormWochentag = string.Empty;
        FormUhrzeit = string.Empty;
        FormEndeUhrzeit = string.Empty;
        FormMaxTrainer = 2;
        FormAufnahmestopp = false;
        FormZusatzbeitrag = false;
        FormZusatzbeitragBezeichnung = string.Empty;
        FormFehler = string.Empty;
        IstFormularSichtbar = true;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void Bearbeiten()
    {
        if (AusgewaehlterKurs == null)
        {
            StatusMessage = "⚠️ Bitte einen Kurs auswählen.";
            return;
        }

        var kurs = AusgewaehlterKurs;
        _bearbeitungsId = kurs.Id;
        FormularTitel = "Kurs bearbeiten";
        FormBezeichnung = kurs.Bezeichnung;
        FormSportart = kurs.Sportart;
        FormZielgruppe = kurs.Zielgruppe ?? "";
        FormWochentag = kurs.Wochentag ?? "";
        FormUhrzeit = kurs.Uhrzeit ?? "";
        FormEndeUhrzeit = kurs.EndeUhrzeit ?? "";
        FormMaxTrainer = kurs.MaxTrainer;
        FormAufnahmestopp = kurs.IstAufnahmestopp;
        FormZusatzbeitrag = kurs.IstZusatzbeitragErforderlich;
        FormZusatzbeitragBezeichnung = kurs.ZusatzbeitragBezeichnung ?? "";
        FormFehler = string.Empty;
        IstFormularSichtbar = true;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private async Task Speichern()
    {
        // --- Eingaben prüfen (Fehlermeldung erscheint im Formular) ---
        if (string.IsNullOrWhiteSpace(FormBezeichnung) || string.IsNullOrWhiteSpace(FormSportart))
        {
            FormFehler = "⚠️ Bezeichnung und Sportart sind Pflichtfelder.";
            return;
        }

        if (string.IsNullOrWhiteSpace(FormWochentag))
        {
            FormFehler = "⚠️ Bitte einen Wochentag wählen.";
            return;
        }

        string? beginn = ZeitNormalisieren(FormUhrzeit);
        string? ende = ZeitNormalisieren(FormEndeUhrzeit);
        if (beginn == null || ende == null)
        {
            FormFehler = "⚠️ Beginn und Ende bitte als Uhrzeit eingeben, z. B. 17:30.";
            return;
        }

        if (string.CompareOrdinal(ende, beginn) <= 0)
        {
            FormFehler = "⚠️ Das Ende muss nach dem Beginn liegen.";
            return;
        }

        FormFehler = string.Empty;

        try
        {
            int auswahlId;

            if (_bearbeitungsId == null)
            {
                var kurs = new Kurs();
                FormInKursUebernehmen(kurs, beginn, ende);
                auswahlId = await _databaseService.KursAnlegenAsync(kurs);
                await _databaseService.ProtokollierenAsync("Kurs angelegt", kurs.Bezeichnung);
                StatusMessage = $"✅ Kurs '{kurs.Bezeichnung}' angelegt.";
            }
            else
            {
                var kurs = await _databaseService.GetKursByIdAsync(_bearbeitungsId.Value);
                if (kurs == null)
                {
                    FormFehler = "❌ Der Kurs wurde nicht gefunden.";
                    return;
                }

                FormInKursUebernehmen(kurs, beginn, ende);
                await _databaseService.KursAktualisierenAsync(kurs);
                await _databaseService.ProtokollierenAsync("Kurs bearbeitet", kurs.Bezeichnung);
                auswahlId = kurs.Id;
                StatusMessage = $"✅ Kurs '{kurs.Bezeichnung}' aktualisiert.";
            }

            IstFormularSichtbar = false;
            await LadenAsync(auswahlId);
        }
        catch (Exception ex)
        {
            FormFehler = $"❌ Fehler: {ex.Message}";
        }
    }

    /// <summary>Schaltet den Aufnahmestopp des markierten Kurses um (ein Klick).</summary>
    [RelayCommand]
    private async Task AufnahmestoppToggle()
    {
        if (AusgewaehlterKurs == null)
        {
            StatusMessage = "⚠️ Bitte einen Kurs auswählen.";
            return;
        }

        try
        {
            var kurs = AusgewaehlterKurs;
            kurs.Aufnahmestopp = kurs.IstAufnahmestopp ? 0 : 1;
            await _databaseService.KursAktualisierenAsync(kurs);

            await _databaseService.ProtokollierenAsync(
                kurs.IstAufnahmestopp ? "Aufnahmestopp gesetzt" : "Aufnahmestopp aufgehoben",
                kurs.Bezeichnung);

            StatusMessage = kurs.IstAufnahmestopp
                ? $"⛔ Aufnahmestopp für '{kurs.Bezeichnung}' gesetzt."
                : $"✅ Aufnahmestopp für '{kurs.Bezeichnung}' aufgehoben.";

            await LadenAsync(kurs.Id);
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task AktivToggle()
    {
        if (AusgewaehlterKurs == null)
        {
            StatusMessage = "⚠️ Bitte einen Kurs auswählen.";
            return;
        }

        try
        {
            var kurs = AusgewaehlterKurs;
            kurs.Aktiv = kurs.IstAktiv ? 0 : 1;
            await _databaseService.KursAktualisierenAsync(kurs);

            string aktion = kurs.IstAktiv ? "aktiviert" : "deaktiviert";
            await _databaseService.ProtokollierenAsync($"Kurs {aktion}", kurs.Bezeichnung);
            StatusMessage = $"✅ '{kurs.Bezeichnung}' {aktion}.";
            await LadenAsync(kurs.Id);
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
        FormFehler = string.Empty;
    }

    [RelayCommand]
    private void Zurueck()
    {
        _navigateTo(new AdminMenuViewModel(_databaseService, _navigateTo));
    }

    // ------------------------------------------------------------------
    // Hilfsmethoden
    // ------------------------------------------------------------------

    /// <summary>Überträgt die Formularwerte in das Kurs-Objekt.</summary>
    private void FormInKursUebernehmen(Kurs kurs, string beginn, string ende)
    {
        kurs.Bezeichnung = FormBezeichnung.Trim();
        kurs.Sportart = FormSportart.Trim();
        kurs.Zielgruppe = string.IsNullOrWhiteSpace(FormZielgruppe) ? null : FormZielgruppe.Trim();
        kurs.Wochentag = FormWochentag.Trim();
        kurs.Uhrzeit = beginn;
        kurs.EndeUhrzeit = ende;
        kurs.MaxTrainer = Math.Max(1, FormMaxTrainer);
        kurs.Aufnahmestopp = FormAufnahmestopp ? 1 : 0;
        kurs.ZusatzbeitragErforderlich = FormZusatzbeitrag ? 1 : 0;
        kurs.ZusatzbeitragBezeichnung = FormZusatzbeitrag && !string.IsNullOrWhiteSpace(FormZusatzbeitragBezeichnung)
            ? FormZusatzbeitragBezeichnung.Trim()
            : null;
    }

    /// <summary>Macht aus "9:00", "9.00" oder "09:00" einheitlich "09:00". Ungültige Eingabe ergibt null.</summary>
    private static string? ZeitNormalisieren(string? eingabe)
    {
        if (string.IsNullOrWhiteSpace(eingabe))
            return null;

        string[] teile = eingabe.Trim().Replace('.', ':').Split(':');
        if (teile.Length == 2
            && int.TryParse(teile[0], out int stunde)
            && int.TryParse(teile[1], out int minute)
            && stunde is >= 0 and <= 23
            && minute is >= 0 and <= 59)
        {
            return $"{stunde:00}:{minute:00}";
        }

        return null;
    }
}