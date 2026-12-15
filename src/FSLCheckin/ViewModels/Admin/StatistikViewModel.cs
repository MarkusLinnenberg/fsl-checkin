using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Models;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels.Admin;

public partial class StatistikViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly IExportService _exportService;
    private readonly Action<ViewModelBase> _navigateTo;

    [ObservableProperty]
    private DateTimeOffset _vonDatum = new DateTimeOffset(DateTime.Now.Year, DateTime.Now.Month, 1, 0, 0, 0, TimeSpan.Zero);

    [ObservableProperty]
    private DateTimeOffset _bisDatum = DateTimeOffset.Now;

    [ObservableProperty]
    private int _ausgewaehlterTab = 0;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public ObservableCollection<Trainer> TrainerAuswahl { get; } = new();

    [ObservableProperty]
    private Trainer? _ausgewaehlterTrainer;

    public ObservableCollection<Kurs> KursAuswahl { get; } = new();

    [ObservableProperty]
    private Kurs? _ausgewaehlterKurs;

    public ObservableCollection<TrainerEinheitEintrag> TrainerEinheiten { get; } = new();
    public ObservableCollection<TeilnehmerBesuchEintrag> TeilnehmerBesuche { get; } = new();
    public ObservableCollection<KursAuslastungEintrag> KursAuslastung { get; } = new();

    public StatistikViewModel(IDatabaseService databaseService, IExportService exportService, Action<ViewModelBase> navigateTo)
    {
        _databaseService = databaseService;
        _exportService = exportService;
        _navigateTo = navigateTo;
        _ = FilterLadenAsync();
    }

    private async Task FilterLadenAsync()
    {
        try
        {
            var trainer = await _databaseService.GetAlleTrainerAsync(nurAktive: false);
            TrainerAuswahl.Clear();
            foreach (var t in trainer) TrainerAuswahl.Add(t);

            var kurse = await _databaseService.GetAlleKurseAsync(nurAktive: false);
            KursAuswahl.Clear();
            foreach (var k in kurse) KursAuswahl.Add(k);
        }
        catch { }
    }

    private string VonString => VonDatum.ToString("yyyy-MM-dd");
    private string BisString => BisDatum.ToString("yyyy-MM-dd");
    private string ZeitraumText => $"{VonDatum:dd.MM.yyyy} – {BisDatum:dd.MM.yyyy}";

    [RelayCommand]
    private void TrainerFilterReset()
    {
        AusgewaehlterTrainer = null;
    }

    [RelayCommand]
    private void KursFilterReset()
    {
        AusgewaehlterKurs = null;
    }

    [RelayCommand]
    private async Task DatenLaden()
    {
        try
        {
            StatusMessage = "Lade Daten...";

            int? trainerId = AusgewaehlterTrainer?.Id;
            int? kursId = AusgewaehlterKurs?.Id;

            // Trainer-Einheiten (gefiltert nach Trainer UND Kurs)
            var trainerDaten = await _databaseService.GetTrainerEinheitenAsync(VonString, BisString, trainerId, kursId);
            TrainerEinheiten.Clear();
            foreach (var t in trainerDaten) TrainerEinheiten.Add(t);

            // Teilnehmer-Besuche (gefiltert nach Kurs)
            var tnDaten = await _databaseService.GetTeilnehmerBesucheAsync(VonString, BisString, kursId, null);
            TeilnehmerBesuche.Clear();
            foreach (var t in tnDaten) TeilnehmerBesuche.Add(t);

            // Kurs-Auslastung
            var kursDaten = await _databaseService.GetKursAuslastungAsync(VonString, BisString);
            KursAuslastung.Clear();
            foreach (var k in kursDaten) KursAuslastung.Add(k);

            StatusMessage = $"✅ Geladen: {TrainerEinheiten.Count} Trainer-Einheiten, {TeilnehmerBesuche.Count} TN-Besuche, {KursAuslastung.Count} Kurse.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ExportCsv()
    {
        try
        {
            string zeitstempel = DateTime.Now.ToString("yyyy-MM-dd_HH-mm");
            string basisPfad = Path.Combine(AppContext.BaseDirectory, "export");
            Directory.CreateDirectory(basisPfad);

            if (AusgewaehlterTab == 0 && TrainerEinheiten.Count > 0)
            {
                string suffix = AusgewaehlterTrainer != null ? $"_{AusgewaehlterTrainer.Nachname}" : "_alle";
                string pfad = Path.Combine(basisPfad, $"trainer-stunden{suffix}_{zeitstempel}.csv");
                await _exportService.ExportCsvAsync(TrainerEinheiten, pfad);
                StatusMessage = $"✅ CSV: {pfad}";
            }
            else if (AusgewaehlterTab == 1 && TeilnehmerBesuche.Count > 0)
            {
                string suffix = AusgewaehlterKurs != null ? $"_{AusgewaehlterKurs.Bezeichnung}" : "_alle";
                string pfad = Path.Combine(basisPfad, $"teilnehmer-anwesenheit{suffix}_{zeitstempel}.csv");
                await _exportService.ExportCsvAsync(TeilnehmerBesuche, pfad);
                StatusMessage = $"✅ CSV: {pfad}";
            }
            else if (AusgewaehlterTab == 2 && KursAuslastung.Count > 0)
            {
                string pfad = Path.Combine(basisPfad, $"kurs-auslastung_{zeitstempel}.csv");
                await _exportService.ExportCsvAsync(KursAuslastung, pfad);
                StatusMessage = $"✅ CSV: {pfad}";
            }
            else
            {
                StatusMessage = "⚠️ Keine Daten. Zuerst 'Daten laden' klicken.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ExportPdf()
    {
        try
        {
            string zeitstempel = DateTime.Now.ToString("yyyy-MM-dd_HH-mm");
            string basisPfad = Path.Combine(AppContext.BaseDirectory, "export");
            Directory.CreateDirectory(basisPfad);

            if (AusgewaehlterTab == 0 && TrainerEinheiten.Count > 0)
            {
                string suffix = AusgewaehlterTrainer != null ? $"_{AusgewaehlterTrainer.Nachname}" : "_alle";
                string pfad = Path.Combine(basisPfad, $"trainer-stunden{suffix}_{zeitstempel}.pdf");
                string? filter = AusgewaehlterTrainer?.VollerName;
                await _exportService.ExportTrainerStundenPdfAsync(TrainerEinheiten, pfad, ZeitraumText, filter);
                StatusMessage = $"✅ PDF: {pfad}";
            }
            else if (AusgewaehlterTab == 1 && TeilnehmerBesuche.Count > 0)
            {
                string suffix = AusgewaehlterKurs != null ? $"_{AusgewaehlterKurs.Bezeichnung}" : "_alle";
                string pfad = Path.Combine(basisPfad, $"teilnehmer-anwesenheit{suffix}_{zeitstempel}.pdf");
                string? filter = AusgewaehlterKurs?.Bezeichnung;
                await _exportService.ExportTeilnehmerAnwesenheitPdfAsync(TeilnehmerBesuche, pfad, ZeitraumText, filter);
                StatusMessage = $"✅ PDF: {pfad}";
            }
            else if (AusgewaehlterTab == 2 && KursAuslastung.Count > 0)
            {
                string pfad = Path.Combine(basisPfad, $"kurs-auslastung_{zeitstempel}.pdf");
                await _exportService.ExportKursAuslastungPdfAsync(KursAuslastung, pfad, ZeitraumText);
                StatusMessage = $"✅ PDF: {pfad}";
            }
            else
            {
                StatusMessage = "⚠️ Keine Daten. Zuerst 'Daten laden' klicken.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Zurueck()
    {
        _navigateTo(new AdminMenuViewModel(_databaseService, _navigateTo));
    }
}