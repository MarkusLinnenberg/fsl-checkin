using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Models;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels;

/// <summary>
/// ViewModel für die manuelle Suche.
/// </summary>
public partial class ManuelleSucheViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly int _einheitId;
    private readonly Kurs _kurs;
    private readonly Func<Task> _nachCheckinCallback;
    private readonly Action _schliessenCallback;

    public ObservableCollection<SuchergebnisEintrag> Ergebnisse { get; } = new();

    [ObservableProperty]
    private string _suchNummer = string.Empty;

    [ObservableProperty]
    private string _suchName = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _istFehler = false;

    public ManuelleSucheViewModel(
        IDatabaseService databaseService,
        int einheitId,
        Kurs kurs,
        Func<Task> nachCheckinCallback,
        Action schliessenCallback)
    {
        _databaseService = databaseService;
        _einheitId = einheitId;
        _kurs = kurs;
        _nachCheckinCallback = nachCheckinCallback;
        _schliessenCallback = schliessenCallback;
    }

    [RelayCommand]
    private async Task Suchen()
    {
        string nummer = SuchNummer?.Trim() ?? "";
        string name = SuchName?.Trim() ?? "";

        if (string.IsNullOrEmpty(nummer) && string.IsNullOrEmpty(name))
        {
            StatusMessage = "⚠️ Bitte Nummer oder Name eingeben.";
            IstFehler = true;
            return;
        }

        try
        {
            Ergebnisse.Clear();
            StatusMessage = string.Empty;

            string suchbegriff = !string.IsNullOrEmpty(nummer) ? nummer : name;

            // Teilnehmer suchen
            var teilnehmer = await _databaseService.SucheTeilnehmerAsync(suchbegriff);
            foreach (var t in teilnehmer)
            {
                Ergebnisse.Add(new SuchergebnisEintrag
                {
                    Id = t.Id,
                    Barcode = t.Barcode,
                    Nachname = t.Nachname,
                    Vorname = t.Vorname,
                    IstTrainer = false,
                    Typ = t.AusweisTyp switch
                    {
                        "schnupper" => "Schnupper",
                        "vorlaeufig" => "Vorläufig",
                        _ => "Mitglied"
                    }
                });
            }

            // Trainer suchen (als potenzielle Teilnehmer)
            var trainer = await _databaseService.GetAlleTrainerAsync(nurAktive: true);
            foreach (var tr in trainer)
            {
                bool passt = (!string.IsNullOrEmpty(nummer) &&
                             tr.Barcode.Contains(nummer, StringComparison.OrdinalIgnoreCase))
                          || (!string.IsNullOrEmpty(name) &&
                             (tr.Vorname.Contains(name, StringComparison.OrdinalIgnoreCase) ||
                              tr.Nachname.Contains(name, StringComparison.OrdinalIgnoreCase)));

                if (passt)
                {
                    // Prüfe ob dieser Trainer nicht schon als Teilnehmer in der Liste ist
                    bool schonInListe = Ergebnisse.Any(e => e.Barcode == tr.Barcode);
                    if (!schonInListe)
                    {
                        Ergebnisse.Add(new SuchergebnisEintrag
                        {
                            Id = tr.Id,
                            Barcode = tr.Barcode,
                            Nachname = tr.Nachname,
                            Vorname = tr.Vorname,
                            IstTrainer = true,
                            Typ = "Trainer"
                        });
                    }
                }
            }

            if (Ergebnisse.Count == 0)
            {
                StatusMessage = "Keine Ergebnisse gefunden.";
                IstFehler = false;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler bei Suche: {ex.Message}";
            IstFehler = true;
        }
    }

    [RelayCommand]
    private async Task Einchecken(SuchergebnisEintrag eintrag)
    {
        if (eintrag == null) return;

        try
        {
            if (eintrag.IstTrainer)
            {
                // Trainer als Teilnehmer einchecken – braucht korrekte TeilnehmerId
                var trainer = await _databaseService.GetTrainerByBarcodeAsync(eintrag.Barcode);
                if (trainer == null) return;

                if (await _databaseService.IstTrainerBereitsZugeordnetAsync(_einheitId, trainer.Id))
                {
                    StatusMessage = $"ℹ️ {eintrag.Vorname} {eintrag.Nachname} ist bereits als Trainer angemeldet.";
                    IstFehler = false;
                    return;
                }

                // Korrekte Teilnehmer-ID ermitteln
                int teilnehmerId = await _databaseService.GetOderErstelleTeilnehmerIdFuerTrainerAsync(trainer);

                if (await _databaseService.IstTeilnehmerBereitsEingechecktAsync(_einheitId, teilnehmerId))
                {
                    StatusMessage = $"ℹ️ {eintrag.Vorname} {eintrag.Nachname} ist bereits eingecheckt.";
                    IstFehler = false;
                    return;
                }

                await _databaseService.TeilnehmerEincheckenAsync(_einheitId, teilnehmerId, istTrainerAlsTeilnehmer: true);

                await _databaseService.ProtokollierenAsync(
                    "Teilnehmer-Check-in",
                    $"Manuelle Suche, Trainer als TN: {eintrag.Vorname} {eintrag.Nachname}",
                    "Trainer",
                    trainer.Id);
            }
            else
            {
                // Normaler Teilnehmer
                if (await _databaseService.IstTeilnehmerBereitsEingechecktAsync(_einheitId, eintrag.Id))
                {
                    StatusMessage = $"ℹ️ {eintrag.Vorname} {eintrag.Nachname} ist bereits eingecheckt.";
                    IstFehler = false;
                    return;
                }

                bool? hatZusatzbeitrag = null;
                if (_kurs.IstZusatzbeitragErforderlich)
                {
                    hatZusatzbeitrag = await _databaseService.HatMitgliedschaftAsync(
                        eintrag.Id, _kurs.ZusatzbeitragBezeichnung ?? _kurs.Sportart);
                }

                await _databaseService.TeilnehmerEincheckenAsync(_einheitId, eintrag.Id, false, hatZusatzbeitrag);

                await _databaseService.ProtokollierenAsync(
                    "Teilnehmer-Check-in",
                    $"Manuelle Suche: {eintrag.Vorname} {eintrag.Nachname}",
                    "Teilnehmer",
                    eintrag.Id);
            }

            await _nachCheckinCallback();
            _schliessenCallback();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler beim Einchecken: {ex.Message}";
            IstFehler = true;
        }
    }

    [RelayCommand]
    private void Abbrechen()
    {
        _schliessenCallback();
    }
}

public class SuchergebnisEintrag
{
    public int Id { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string Nachname { get; set; } = string.Empty;
    public string Vorname { get; set; } = string.Empty;
    public bool IstTrainer { get; set; }
    public string Typ { get; set; } = string.Empty;
}