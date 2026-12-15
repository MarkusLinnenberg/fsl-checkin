using CommunityToolkit.Mvvm.ComponentModel;
using FSLCheckin.Services;
using FSLCheckin.Helpers;

namespace FSLCheckin.ViewModels;

/// <summary>
/// Steuert die Navigation zwischen Views (Login → Kursauswahl → Aktive Einheit → ...).
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;

    [ObservableProperty]
    private ViewModelBase _currentView;

    public string Titel => DatabasePathProvider.DemoModus
        ? "FSL-Checkin – Freizeit-Sportverein Lehen e.V. – DEMO (Testdaten)"
        : "FSL-Checkin – Freizeit-Sportverein Lehen e.V.";

    public MainWindowViewModel(IDatabaseService databaseService)
    {
        _databaseService = databaseService;
        _currentView = new LoginViewModel(_databaseService, NavigateTo);
    }

    public void NavigateTo(ViewModelBase viewModel)
    {
        CurrentView = viewModel;
    }
}