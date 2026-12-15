using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Models;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels;

/// <summary>
/// ViewModel für die aktive Trainingseinheit.
/// </summary>
public partial class AktiveEinheitViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;
    private readonly Trainer _angemeldeterTrainer;
    private readonly int _einheitId;
    private readonly Kurs _kurs;
    private int _maxTrainer = 2;
    private readonly EinheitStartArt _startArt;

    public ObservableCollection<TeilnehmerListeEintrag> TeilnehmerListe { get; } = new();

    [ObservableProperty]
    private string _barcodeInput = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _istFehler = false;

    [ObservableProperty]
    private int _teilnehmerAnzahl = 0;

    [ObservableProperty]
    private string _trainerNamen = string.Empty;

    // Trainer-Dialog
    [ObservableProperty]
    private bool _istTrainerDialogSichtbar = false;

    [ObservableProperty]
    private string _trainerBarcodeInput = string.Empty;

    [ObservableProperty]
    private string _trainerDialogStatus = string.Empty;

    [ObservableProperty]
    private bool _kannTrainerHinzufuegen = true;

    private int _aktuelleTrainerAnzahl = 1;

    // Schnupper-Dialog
    [ObservableProperty]
    private bool _istSchnupperDialogSichtbar = false;

    [ObservableProperty]
    private string _schnupperVorname = string.Empty;

    [ObservableProperty]
    private string _schnupperNachname = string.Empty;

    [ObservableProperty]
    private string _schnupperBarcode = string.Empty;

    private Teilnehmer? _schnupperTeilnehmerInRegistrierung;

    // Manuelle Suche
    [ObservableProperty]
    private bool _istSucheDialogSichtbar = false;

    [ObservableProperty]
    private ManuelleSucheViewModel? _sucheViewModel;

    // Kurs-Infos
    public string KursBezeichnung => _kurs.Bezeichnung;
    public string Datum {get; }
    public string StartUhrzeit { get; }
    public bool ZeigeMitgliedschaftSpalte => _kurs.IstZusatzbeitragErforderlich;

    public AktiveEinheitViewModel(
        IDatabaseService databaseService,
        Action<ViewModelBase> navigateTo,
        Trainer trainer,
        Trainingseinheit einheit,
        Kurs kurs,
        EinheitStartArt startArt = EinheitStartArt.Neu)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
        _angemeldeterTrainer = trainer;
        _einheitId = einheit.Id;
        _kurs = kurs;
        _startArt = startArt;

        // Datum und Startzeit kommen aus der Datenbank (wichtig beim Fortsetzen nach einem Absturz)
        StartUhrzeit = einheit.StartUhrzeit;
        Datum = DateTime.TryParse(einheit.Datum, out var datum)
            ? datum.ToString("dd.MM.yyyy")
            : einheit.Datum;
        TrainerNamen = trainer.ListenName;

        _ = InitAsync();
    }

    private async Task InitAsync()
    {
        try
        {
            _maxTrainer = _kurs.MaxTrainer > 0 ? _kurs.MaxTrainer : 2;

            await TrainerNamenLadenAsync();
            await TeilnehmerListeLadenAsync();
            AktualisiereTrainerButton();

            // Hinweis, wenn eine bestehende Einheit weitergeführt wird
            if (_startArt == EinheitStartArt.Fortgesetzt)
            {
                StatusMessage = $"ℹ️ Einheit von heute fortgesetzt (Start {StartUhrzeit}, {TeilnehmerAnzahl} Teilnehmer bereits erfasst).";
                IstFehler = false;
            }
            else if (_startArt == EinheitStartArt.WiedergeoeffnetNachEnde)
            {
                StatusMessage = $"ℹ️ Beendete Einheit wieder geöffnet (Start {StartUhrzeit}, {TeilnehmerAnzahl} Teilnehmer bereits erfasst).";
                IstFehler = false;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler beim Laden: {ex.Message}";
            IstFehler = true;
        }
    }

    private async Task TrainerNamenLadenAsync()
    {
        var trainerAnwesenheit = await _databaseService.GetTrainerAnwesenheitAsync(_einheitId);
        var liste = trainerAnwesenheit.ToList();
        TrainerNamen = string.Join(", ", liste.Select(t => t.TrainerName));
        _aktuelleTrainerAnzahl = liste.Count;
    }

    private void AktualisiereTrainerButton()
    {
        KannTrainerHinzufuegen = _aktuelleTrainerAnzahl < _maxTrainer;
    }

    private async Task TeilnehmerListeLadenAsync()
    {
        var anwesenheit = await _databaseService.GetTeilnehmerAnwesenheitAsync(_einheitId);
        TeilnehmerListe.Clear();

        int nummer = 1;
        foreach (var eintrag in anwesenheit)
        {
            TeilnehmerListe.Add(new TeilnehmerListeEintrag
            {
                Nummer = nummer++,
                Nachname = eintrag.Nachname ?? "",
                Vorname = eintrag.Vorname ?? "",
                Uhrzeit = eintrag.CheckinUhrzeit,
                MitgliedschaftStatus = await ErmittleMitgliedschaftStatusAsync(eintrag)
            });
        }

        TeilnehmerAnzahl = TeilnehmerListe.Count;
    }

    private async Task<string> ErmittleMitgliedschaftStatusAsync(TeilnehmerAnwesenheit eintrag)
    {
        if (!_kurs.IstZusatzbeitragErforderlich)
            return "";

        if (eintrag.AusweisTyp == "schnupper")
            return $"🟡 Schnupper ({eintrag.SchnupperAnzahl}/{eintrag.SchnupperMax})";

        if (eintrag.AusweisTyp == "vorlaeufig")
            return "🔵 Vorläufig";

        bool hatMitgliedschaft = await _databaseService.HatMitgliedschaftAsync(
            eintrag.TeilnehmerId, _kurs.ZusatzbeitragBezeichnung ?? _kurs.Sportart);

        return hatMitgliedschaft
            ? $"✅ {_kurs.ZusatzbeitragBezeichnung ?? _kurs.Sportart}"
            : $"⚠️ kein {_kurs.ZusatzbeitragBezeichnung ?? _kurs.Sportart}";
    }

    // =========================================================================
    // BARCODE-VERARBEITUNG
    // =========================================================================

    [RelayCommand]
    private async Task BarcodeEingabeBestaetigen()
    {
        string barcode = BarcodeInput?.Trim() ?? string.Empty;
        BarcodeInput = string.Empty;

        if (string.IsNullOrEmpty(barcode))
            return;

        if (IstSchnupperDialogSichtbar || IstTrainerDialogSichtbar || IstSucheDialogSichtbar)
            return;

        try
        {
            await VerarbeiteBarcode(barcode);
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
            IstFehler = true;
        }
    }

    private async Task VerarbeiteBarcode(string barcode)
    {
        // 1. Suche in Teilnehmer-Tabelle
        var teilnehmer = await _databaseService.GetTeilnehmerByBarcodeAsync(barcode);
        if (teilnehmer != null)
        {
            await VerarbeiteTeilnehmerCheckin(teilnehmer);
            return;
        }

        // 2. Suche in Trainer-Tabelle (Trainer als Teilnehmer)
        var trainer = await _databaseService.GetTrainerByBarcodeAsync(barcode);
        if (trainer != null)
        {
            await VerarbeiteTrainerAlsTeilnehmer(trainer);
            return;
        }

        // 3. Nicht gefunden
        StatusMessage = "❌ Ausweis nicht bekannt. Bitte erneut scannen oder manuelle Suche verwenden.";
        IstFehler = true;
    }

    private async Task VerarbeiteTeilnehmerCheckin(Teilnehmer teilnehmer)
    {
        // Spezialfall: Ist diese Person auch Trainer UND Kursleiter?
        var alsoTrainer = await _databaseService.GetTrainerByBarcodeAsync(teilnehmer.Barcode);
        if (alsoTrainer != null && await _databaseService.IstTrainerBereitsZugeordnetAsync(_einheitId, alsoTrainer.Id))
        {
            StatusMessage = $"ℹ️ {teilnehmer.VollerName} ist bereits als Trainer für diesen Kurs angemeldet.";
            IstFehler = false;
            return;
        }

        // Duplikat-Prüfung
        if (await _databaseService.IstTeilnehmerBereitsEingechecktAsync(_einheitId, teilnehmer.Id))
        {
            StatusMessage = $"ℹ️ {teilnehmer.VollerName} ist bereits eingecheckt.";
            IstFehler = false;
            return;
        }

        // Schnupperkarte: Sonderbehandlung
        if (teilnehmer.IstSchnupperkarte)
        {
             // NEU: Aufnahmestopp - in diesem Kurs sind keine Schnupperkarten zugelassen
            if (_kurs.IstAufnahmestopp)
            {
                StatusMessage = "⛔ Aufnahmestopp: In diesem Kurs ist Schnuppern nicht möglich.";
                IstFehler = true;
                return;
            }

            if (string.IsNullOrWhiteSpace(teilnehmer.Nachname))
            {
                ZeigeSchnupperRegistrierungDialog(teilnehmer);
                return;
            }

            if (!teilnehmer.SchnupperkarteGueltig)
            {
                StatusMessage = $"❌ Schnupperkarte von {teilnehmer.VollerName} ist abgelaufen ({teilnehmer.SchnupperAnzahl}/{teilnehmer.SchnupperMax} Nutzungen).";
                IstFehler = true;
                return;
            }

            await _databaseService.SchnupperAnzahlErhoehenAsync(teilnehmer.Id);
            teilnehmer.SchnupperAnzahl++;
        }

        // Zusatzbeitrag prüfen
        bool? hatZusatzbeitrag = null;
        string mitgliedschaftHinweis = "";

        if (_kurs.IstZusatzbeitragErforderlich && !teilnehmer.IstSchnupperkarte)
        {
            hatZusatzbeitrag = await _databaseService.HatMitgliedschaftAsync(
                teilnehmer.Id, _kurs.ZusatzbeitragBezeichnung ?? _kurs.Sportart);

            if (teilnehmer.IstVorlaeufig)
                mitgliedschaftHinweis = " (🔵 Vorläufig)";
            else if (hatZusatzbeitrag == true)
                mitgliedschaftHinweis = $" (✅ {_kurs.ZusatzbeitragBezeichnung ?? _kurs.Sportart})";
            else
                mitgliedschaftHinweis = $" (⚠️ kein {_kurs.ZusatzbeitragBezeichnung ?? _kurs.Sportart})";
        }

        // Check-in durchführen (mit Trainer-Flag falls zutreffend)
        bool istTrainerAlsTN = alsoTrainer != null;
        await _databaseService.TeilnehmerEincheckenAsync(_einheitId, teilnehmer.Id, istTrainerAlsTN, hatZusatzbeitrag);

        await _databaseService.ProtokollierenAsync(
            "Teilnehmer-Check-in",
            $"Teilnehmer: {teilnehmer.VollerName}, Kurs: {_kurs.Bezeichnung}",
            "Teilnehmer",
            teilnehmer.Id);

        await TeilnehmerListeLadenAsync();

        if (teilnehmer.IstSchnupperkarte)
            StatusMessage = $"✅ {teilnehmer.VollerName} eingecheckt (🟡 Schnupper {teilnehmer.SchnupperAnzahl}/{teilnehmer.SchnupperMax})";
        else
            StatusMessage = $"✅ {teilnehmer.VollerName} eingecheckt{mitgliedschaftHinweis}";
        IstFehler = false;
    }

    /// <summary>
    /// Ein Trainer scannt seinen Ausweis – er wird als Teilnehmer eingecheckt.
    /// Erstellt bei Bedarf einen Teilnehmer-Eintrag für den Trainer.
    /// </summary>
    private async Task VerarbeiteTrainerAlsTeilnehmer(Trainer trainer)
    {
        // Ist bereits Kursleiter?
        if (await _databaseService.IstTrainerBereitsZugeordnetAsync(_einheitId, trainer.Id))
        {
            StatusMessage = $"ℹ️ {trainer.VollerName} ist bereits als Trainer für diesen Kurs angemeldet.";
            IstFehler = false;
            return;
        }

        // Korrekte Teilnehmer-ID ermitteln (erstellt ggf. einen TN-Eintrag)
        int teilnehmerId = await _databaseService.GetOderErstelleTeilnehmerIdFuerTrainerAsync(trainer);

        // Duplikat-Prüfung mit der korrekten TeilnehmerId
        if (await _databaseService.IstTeilnehmerBereitsEingechecktAsync(_einheitId, teilnehmerId))
        {
            StatusMessage = $"ℹ️ {trainer.VollerName} ist bereits als Teilnehmer eingecheckt.";
            IstFehler = false;
            return;
        }

        // Check-in mit korrekter TeilnehmerId
        await _databaseService.TeilnehmerEincheckenAsync(_einheitId, teilnehmerId, istTrainerAlsTeilnehmer: true);

        await _databaseService.ProtokollierenAsync(
            "Teilnehmer-Check-in",
            $"Trainer als Teilnehmer: {trainer.VollerName}, Kurs: {_kurs.Bezeichnung}",
            "Trainer",
            trainer.Id);

        await TeilnehmerListeLadenAsync();

        StatusMessage = $"✅ {trainer.VollerName} als Teilnehmer eingecheckt.";
        IstFehler = false;
    }

    // =========================================================================
    // MANUELLE SUCHE
    // =========================================================================

    [RelayCommand]
    private void ManuelleSucheOeffnen()
    {
        SucheViewModel = new ManuelleSucheViewModel(
            _databaseService,
            _einheitId,
            _kurs,
            nachCheckinCallback: async () => await TeilnehmerListeLadenAsync(),
            schliessenCallback: () =>
            {
                IstSucheDialogSichtbar = false;
                SucheViewModel = null;
            });
        IstSucheDialogSichtbar = true;
    }

    // =========================================================================
    // TRAINER HINZUFÜGEN
    // =========================================================================

    [RelayCommand]
    private void TrainerHinzufuegenDialogOeffnen()
    {
        TrainerBarcodeInput = string.Empty;
        TrainerDialogStatus = string.Empty;
        IstTrainerDialogSichtbar = true;
    }

    [RelayCommand]
    private async Task TrainerBarcodeBestaetigen()
    {
        string barcode = TrainerBarcodeInput?.Trim() ?? string.Empty;
        TrainerBarcodeInput = string.Empty;

        if (string.IsNullOrEmpty(barcode))
            return;

        try
        {
            var trainer = await _databaseService.GetTrainerByBarcodeAsync(barcode);

            if (trainer == null)
            {
                TrainerDialogStatus = "❌ Kein gültiger Trainerausweis.";
                return;
            }

            if (await _databaseService.IstTrainerBereitsZugeordnetAsync(_einheitId, trainer.Id))
            {
                TrainerDialogStatus = $"ℹ️ {trainer.VollerName} ist bereits als Trainer eingetragen.";
                return;
            }

            await _databaseService.TrainerHinzufuegenAsync(_einheitId, trainer.Id);

            await _databaseService.ProtokollierenAsync(
                "Trainer hinzugefügt",
                $"Trainer: {trainer.VollerName}, Kurs: {_kurs.Bezeichnung}",
                "Trainer",
                trainer.Id);

            IstTrainerDialogSichtbar = false;
            await TrainerNamenLadenAsync();
            AktualisiereTrainerButton();

            StatusMessage = $"✅ {trainer.VollerName} als Trainer hinzugefügt.";
            IstFehler = false;
        }
        catch (Exception ex)
        {
            TrainerDialogStatus = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private void TrainerDialogSchliessen()
    {
        IstTrainerDialogSichtbar = false;
        TrainerDialogStatus = string.Empty;
    }

    // =========================================================================
    // SCHNUPPER-REGISTRIERUNG
    // =========================================================================

    private void ZeigeSchnupperRegistrierungDialog(Teilnehmer teilnehmer)
    {
        _schnupperTeilnehmerInRegistrierung = teilnehmer;
        SchnupperBarcode = teilnehmer.Barcode;
        SchnupperVorname = string.Empty;
        SchnupperNachname = string.Empty;
        IstSchnupperDialogSichtbar = true;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private async Task SchnupperRegistrierungBestaetigen()
    {
        if (string.IsNullOrWhiteSpace(SchnupperVorname) || string.IsNullOrWhiteSpace(SchnupperNachname))
        {
            StatusMessage = "⚠️ Bitte Vor- und Nachname eingeben.";
            IstFehler = true;
            return;
        }

        if (_schnupperTeilnehmerInRegistrierung == null)
            return;

        try
        {
            _schnupperTeilnehmerInRegistrierung.Vorname = SchnupperVorname.Trim();
            _schnupperTeilnehmerInRegistrierung.Nachname = SchnupperNachname.Trim();
            _schnupperTeilnehmerInRegistrierung.SchnupperAnzahl = 1;
            await _databaseService.TeilnehmerAktualisierenAsync(_schnupperTeilnehmerInRegistrierung);

            await _databaseService.TeilnehmerEincheckenAsync(
                _einheitId, _schnupperTeilnehmerInRegistrierung.Id, false, null);

            await _databaseService.ProtokollierenAsync(
                "Schnupperkarte registriert",
                $"Karte: {SchnupperBarcode}, Name: {SchnupperVorname} {SchnupperNachname}",
                "Teilnehmer",
                _schnupperTeilnehmerInRegistrierung.Id);

            string name = $"{SchnupperVorname} {SchnupperNachname}";
            int max = _schnupperTeilnehmerInRegistrierung.SchnupperMax;

            IstSchnupperDialogSichtbar = false;
            _schnupperTeilnehmerInRegistrierung = null;

            await TeilnehmerListeLadenAsync();

            StatusMessage = $"✅ {name} registriert und eingecheckt (🟡 Schnupper 1/{max})";
            IstFehler = false;
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler bei Registrierung: {ex.Message}";
            IstFehler = true;
        }
    }

    [RelayCommand]
    private void SchnupperRegistrierungAbbrechen()
    {
        IstSchnupperDialogSichtbar = false;
        _schnupperTeilnehmerInRegistrierung = null;
        StatusMessage = string.Empty;
    }

    // =========================================================================
    // KURS BEENDEN
    // =========================================================================

    [RelayCommand]
    private async Task KursBeenden()
    {
        try
        {
            await _databaseService.TrainingseinheitBeendenAsync(_einheitId);

            await _databaseService.ProtokollierenAsync(
                "Kurs beendet",
                $"Kurs: {_kurs.Bezeichnung}, Teilnehmer: {TeilnehmerAnzahl}",
                "Trainer",
                _angemeldeterTrainer.Id);

            _navigateTo(new ZusammenfassungViewModel(
                _databaseService, _navigateTo, _angemeldeterTrainer,
                _kurs, TeilnehmerAnzahl, StartUhrzeit, TrainerNamen));
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler beim Beenden: {ex.Message}";
            IstFehler = true;
        }
    }
}

public class TeilnehmerListeEintrag
{
    public int Nummer { get; set; }
    public string Nachname { get; set; } = string.Empty;
    public string Vorname { get; set; } = string.Empty;
    public string MitgliedschaftStatus { get; set; } = string.Empty;
    public string Uhrzeit { get; set; } = string.Empty;
}