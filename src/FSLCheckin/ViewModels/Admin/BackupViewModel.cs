using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels.Admin;

/// <summary>
/// Admin-Seite "Datensicherung": zeigt den Stand der automatischen Sicherungen
/// und erlaubt eine Sicherung auf Knopfdruck.
/// </summary>
public partial class BackupViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly IBackupService _backupService;
    private readonly Action<ViewModelBase> _navigateTo;

    [ObservableProperty] private string _datenbankPfad = string.Empty;
    [ObservableProperty] private string _backupOrdner = string.Empty;
    [ObservableProperty] private string _lokalText = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public BackupViewModel(
        IDatabaseService databaseService,
        IBackupService backupService,
        Action<ViewModelBase> navigateTo)
    {
        _databaseService = databaseService;
        _backupService = backupService;
        _navigateTo = navigateTo;
        _ = StatusLadenAsync();
    }

    private async Task StatusLadenAsync()
    {
        try
        {
            var status = await Task.Run(() => _backupService.GetStatus());

            DatenbankPfad = status.DatenbankPfad;
            BackupOrdner = status.BackupOrdner;
            LokalText = status.Anzahl == 0
                ? "Noch keine Sicherung vorhanden."
                : $"Letzte Sicherung: {status.LetzteSicherung?.ToString("dd.MM.yyyy HH:mm")} Uhr ({status.Anzahl} Datei(en) vorhanden)";
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task JetztSichern()
    {
        StatusMessage = "💾 Sicherung läuft …";

        try
        {
            var ergebnis = await _backupService.SichernAsync(BackupAnlass.Manuell);

            StatusMessage = ergebnis.Zusammenfassung;
            if (!ergebnis.Ok && !string.IsNullOrEmpty(ergebnis.Fehler))
                StatusMessage += " (" + ergebnis.Fehler + ")";

            await StatusLadenAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private void BackupOrdnerOeffnen()
    {
        try
        {
            Directory.CreateDirectory(_backupService.BackupOrdner);

            if (OperatingSystem.IsWindows())
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + _backupService.BackupOrdner + "\"") { UseShellExecute = true });
            else if (OperatingSystem.IsMacOS())
                Process.Start("open", _backupService.BackupOrdner);
            else
                Process.Start("xdg-open", _backupService.BackupOrdner);
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Der Ordner konnte nicht geöffnet werden: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Zurueck()
    {
        _navigateTo(new AdminMenuViewModel(_databaseService, _navigateTo));
    }
}