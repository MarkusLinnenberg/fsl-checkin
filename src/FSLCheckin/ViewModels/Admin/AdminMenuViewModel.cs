using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Helpers;
using FSLCheckin.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FSLCheckin.ViewModels.Admin;

/// <summary>
/// Hauptmenü des Admin-Bereichs (mit Dialog "Passwort ändern").
/// </summary>
public partial class AdminMenuViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    // Dialog "Passwort ändern"
    [ObservableProperty]
    private bool _istPasswortDialogSichtbar = false;

    [ObservableProperty]
    private string _altesPasswort = string.Empty;

    [ObservableProperty]
    private string _neuesPasswort = string.Empty;

    [ObservableProperty]
    private string _neuesPasswortWiederholung = string.Empty;

    [ObservableProperty]
    private string _passwortDialogStatus = string.Empty;

    /// <summary>Beschriftung im Dialog (die Mindestlänge steht nur in PasswordHasher).</summary>
    public string NeuesPasswortLabel => $"Neues Passwort (mindestens {PasswordHasher.MinLaenge} Zeichen):";

    public AdminMenuViewModel(IDatabaseService databaseService, Action<ViewModelBase> navigateTo)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
    }

    [RelayCommand]
    private void TrainerVerwalten()
    {
        _navigateTo(new TrainerVerwaltungViewModel(_databaseService, _navigateTo));
    }

    [RelayCommand]
    private void TeilnehmerVerwalten()
    {
        _navigateTo(new TeilnehmerVerwaltungViewModel(_databaseService, _navigateTo));
    }

    [RelayCommand]
    private void KurseVerwalten()
    {
        _navigateTo(new KursVerwaltungViewModel(_databaseService, _navigateTo));
    }

    [RelayCommand]
    private void Auswertungen()
    {
        var exportService = new ExportService();
        _navigateTo(new StatistikViewModel(_databaseService, exportService, _navigateTo));
    }

    [RelayCommand]
    private void DatensicherungOeffnen()
    {
        var backup = App.Services?.GetService<IBackupService>();
        if (backup == null)
        {
            StatusMessage = "❌ Die Datensicherung steht nicht zur Verfügung.";
            return;
        }

        _navigateTo(new BackupViewModel(_databaseService, backup, _navigateTo));
    }

    [RelayCommand]
    private void Zurueck()
    {
        _navigateTo(new LoginViewModel(_databaseService, _navigateTo));
    }

    // =========================================================================
    // PASSWORT ÄNDERN
    // =========================================================================

    [RelayCommand]
    private void PasswortAendernOeffnen()
    {
        PasswortDialogFelderLeeren();
        StatusMessage = string.Empty;
        IstPasswortDialogSichtbar = true;
    }

    [RelayCommand]
    private void PasswortAendernAbbrechen()
    {
        PasswortDialogFelderLeeren();
        IstPasswortDialogSichtbar = false;
    }

    [RelayCommand]
    private async Task PasswortAendernSpeichern()
    {
        string alt = AltesPasswort ?? string.Empty;
        string neu = NeuesPasswort ?? string.Empty;
        string wiederholung = NeuesPasswortWiederholung ?? string.Empty;

        if (string.IsNullOrEmpty(alt))
        {
            PasswortDialogStatus = "⚠️ Bitte das aktuelle Passwort eingeben.";
            return;
        }

        string? problem = PasswordHasher.PruefeNeuesPasswort(neu, wiederholung);
        if (problem != null)
        {
            PasswortDialogStatus = problem;
            return;
        }

        try
        {
            // Aktuelles Passwort prüfen (bcrypt ist absichtlich langsam -> im Hintergrund)
            string? hash = await _databaseService.GetEinstellungAsync(PasswordHasher.EinstellungsSchluessel);
            if (string.IsNullOrEmpty(hash) || !await Task.Run(() => PasswordHasher.Verify(alt, hash)))
            {
                PasswortDialogStatus = "❌ Das aktuelle Passwort ist falsch.";
                return;
            }

            string neuerHash = await Task.Run(() => PasswordHasher.Hash(neu));
            await _databaseService.SetEinstellungAsync(PasswordHasher.EinstellungsSchluessel, neuerHash);
            await _databaseService.ProtokollierenAsync("Admin-Passwort geändert");

            PasswortDialogFelderLeeren();
            IstPasswortDialogSichtbar = false;
            StatusMessage = "✅ Das Passwort wurde geändert. Bitte gut aufbewahren.";
        }
        catch (Exception ex)
        {
            PasswortDialogStatus = $"❌ Fehler: {ex.Message}";
        }
    }

    private void PasswortDialogFelderLeeren()
    {
        AltesPasswort = string.Empty;
        NeuesPasswort = string.Empty;
        NeuesPasswortWiederholung = string.Empty;
        PasswortDialogStatus = string.Empty;
    }
}