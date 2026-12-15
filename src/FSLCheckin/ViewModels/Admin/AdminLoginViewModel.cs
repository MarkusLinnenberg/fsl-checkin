using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FSLCheckin.Helpers;
using FSLCheckin.Services;

namespace FSLCheckin.ViewModels.Admin;

/// <summary>
/// Zugang zum Admin-Bereich.
/// Ist schon ein Passwort festgelegt, wird es abgefragt.
/// Ist noch keines festgelegt (erste Einrichtung), wird es hier festgelegt (zweimal eingeben).
/// </summary>
public partial class AdminLoginViewModel : ViewModelBase
{
    private readonly IDatabaseService _databaseService;
    private readonly Action<ViewModelBase> _navigateTo;

    [ObservableProperty]
    private string _passwortInput = string.Empty;

    [ObservableProperty]
    private string _passwortWiederholung = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>True, solange noch kein Passwort festgelegt wurde.</summary>
    [ObservableProperty]
    private bool _istErsteinrichtung = false;

    [ObservableProperty]
    private string _titel = "Admin-Bereich";

    [ObservableProperty]
    private string _hinweis = "Bitte das Admin-Passwort eingeben.";

    [ObservableProperty]
    private string _bestaetigenText = "Anmelden";

    public AdminLoginViewModel(IDatabaseService databaseService, Action<ViewModelBase> navigateTo)
    {
        _databaseService = databaseService;
        _navigateTo = navigateTo;
        _ = ModusErmittelnAsync();
    }

    /// <summary>Prüft, ob schon ein Passwort existiert, und stellt die Anzeige entsprechend ein.</summary>
    private async Task ModusErmittelnAsync()
    {
        try
        {
            string? hash = await _databaseService.GetEinstellungAsync(PasswordHasher.EinstellungsSchluessel);
            IstErsteinrichtung = string.IsNullOrEmpty(hash);

            if (IstErsteinrichtung)
            {
                Titel = "Admin-Passwort festlegen";
                Hinweis = $"Für den Admin-Bereich ist noch kein Passwort festgelegt. " +
                          $"Bitte jetzt eines wählen (mindestens {PasswordHasher.MinLaenge} Zeichen), " +
                          "notieren und dem Vorstand mitteilen. Es kann später im Admin-Bereich geändert werden.";
                BestaetigenText = "Passwort speichern";
            }
            else
            {
                Titel = "Admin-Bereich";
                Hinweis = "Bitte das Admin-Passwort eingeben.";
                BestaetigenText = "Anmelden";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task PasswortBestaetigen()
    {
        StatusMessage = string.Empty;

        if (IstErsteinrichtung)
            await PasswortFestlegenAsync();
        else
            await AnmeldenAsync();
    }

    private async Task AnmeldenAsync()
    {
        string passwort = PasswortInput ?? string.Empty;
        PasswortInput = string.Empty;

        if (string.IsNullOrEmpty(passwort))
        {
            StatusMessage = "⚠️ Bitte das Passwort eingeben.";
            return;
        }

        try
        {
            string? hash = await _databaseService.GetEinstellungAsync(PasswordHasher.EinstellungsSchluessel);

            if (string.IsNullOrEmpty(hash))
            {
                // Es ist (noch) kein Passwort festgelegt -> Einrichtung anzeigen
                await ModusErmittelnAsync();
                return;
            }

            // bcrypt ist absichtlich langsam -> im Hintergrund prüfen, damit die Oberfläche nicht hängt
            bool korrekt = await Task.Run(() => PasswordHasher.Verify(passwort, hash));

            if (korrekt)
            {
                await _databaseService.ProtokollierenAsync("Admin-Login");
                _navigateTo(new AdminMenuViewModel(_databaseService, _navigateTo));
            }
            else
            {
                await _databaseService.ProtokollierenAsync("Admin-Login fehlgeschlagen");
                StatusMessage = "❌ Falsches Passwort.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    private async Task PasswortFestlegenAsync()
    {
        string neu = PasswortInput ?? string.Empty;
        string wiederholung = PasswortWiederholung ?? string.Empty;

        string? problem = PasswordHasher.PruefeNeuesPasswort(neu, wiederholung);
        if (problem != null)
        {
            StatusMessage = problem;
            return;
        }

        try
        {
            // Sicherheitsnetz: ein bereits festgelegtes Passwort wird hier nie überschrieben
            string? vorhanden = await _databaseService.GetEinstellungAsync(PasswordHasher.EinstellungsSchluessel);
            if (!string.IsNullOrEmpty(vorhanden))
            {
                await ModusErmittelnAsync();
                StatusMessage = "ℹ️ Es ist bereits ein Passwort festgelegt. Bitte damit anmelden.";
                return;
            }

            string hash = await Task.Run(() => PasswordHasher.Hash(neu));
            await _databaseService.SetEinstellungAsync(PasswordHasher.EinstellungsSchluessel, hash);
            await _databaseService.ProtokollierenAsync("Admin-Passwort festgelegt");
            await _databaseService.ProtokollierenAsync("Admin-Login");

            PasswortInput = string.Empty;
            PasswortWiederholung = string.Empty;
            _navigateTo(new AdminMenuViewModel(_databaseService, _navigateTo));
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Zurueck()
    {
        _navigateTo(new LoginViewModel(_databaseService, _navigateTo));
    }
}