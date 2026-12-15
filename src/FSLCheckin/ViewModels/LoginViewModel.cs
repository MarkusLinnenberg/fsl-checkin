using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Services;
using FSLCheckin.ViewModels.Admin;

namespace FSLCheckin.ViewModels;

/// <summary>
/// ViewModel für den Login-Bildschirm.
/// </summary>
public partial class LoginViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;

    [ObservableProperty]
    private string _barcodeInput = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _istFehler = false;

    public LoginViewModel(IDatabaseService databaseService, Action<ViewModelBase> navigateTo)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
    }

    [RelayCommand]
    private async Task BarcodeEingabeBestaetigen()
    {
        string barcode = BarcodeInput?.Trim() ?? string.Empty;
        BarcodeInput = string.Empty;

        if (string.IsNullOrEmpty(barcode))
            return;

        try
        {
            var trainer = await _databaseService.GetTrainerByBarcodeAsync(barcode);

            if (trainer != null)
            {
                IstFehler = false;
                StatusMessage = string.Empty;

                await _databaseService.ProtokollierenAsync(
                    "Trainer-Login",
                    $"Trainer: {trainer.VollerName}",
                    "Trainer",
                    trainer.Id);

                _navigateTo(new KursauswahlViewModel(_databaseService, _navigateTo, trainer));
            }
            else
            {
                StatusMessage = "❌ Kein gültiger Trainerausweis. Bitte erneut scannen.";
                IstFehler = true;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
            IstFehler = true;
        }
    }

    [RelayCommand]
    private void AdminBereichOeffnen()
    {
        _navigateTo(new AdminLoginViewModel(_databaseService, _navigateTo));
    }
}