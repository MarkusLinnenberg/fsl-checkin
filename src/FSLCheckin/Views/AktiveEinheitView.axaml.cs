using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using FSLCheckin.ViewModels;

namespace FSLCheckin.Views;

/// <summary>
/// Bildschirm der laufenden Trainingseinheit.
/// Der Cursor muss IMMER im richtigen Eingabefeld stehen: im Scanfeld
/// oder - solange ein Dialog offen ist - im Eingabefeld dieses Dialogs.
/// </summary>
public partial class AktiveEinheitView : UserControl
{
    private AktiveEinheitViewModel? _vm;
    private bool _angezeigt;

    public AktiveEinheitView()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (_angezeigt)
                ViewModelVerbinden();
        };

        AttachedToVisualTree += (_, _) =>
        {
            _angezeigt = true;
            ViewModelVerbinden();
            FokusSetzen();
        };

        DetachedFromVisualTree += (_, _) =>
        {
            _angezeigt = false;
            ViewModelTrennen();
        };

        // Nach jedem Mausklick (auch auf Buttons und Tabelle) zurück ins Scanfeld.
        // handledEventsToo: auch wenn ein Button den Klick schon verarbeitet hat.
        AddHandler(PointerReleasedEvent, OnKlickImFenster, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>True, solange Suche-, Trainer- oder Schnupper-Dialog offen ist.</summary>
    private bool IstDialogOffen =>
        _vm != null &&
        (_vm.IstSucheDialogSichtbar || _vm.IstTrainerDialogSichtbar || _vm.IstSchnupperDialogSichtbar);

    private void ViewModelVerbinden()
    {
        var neu = DataContext as AktiveEinheitViewModel;
        if (ReferenceEquals(neu, _vm))
            return;

        ViewModelTrennen();
        _vm = neu;
        if (_vm != null)
            _vm.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void ViewModelTrennen()
    {
        if (_vm != null)
            _vm.PropertyChanged -= OnViewModelPropertyChanged;
        _vm = null;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Dialog geöffnet oder geschlossen -> Cursor ins passende Feld setzen
        if (e.PropertyName == nameof(AktiveEinheitViewModel.IstSucheDialogSichtbar) ||
            e.PropertyName == nameof(AktiveEinheitViewModel.IstTrainerDialogSichtbar) ||
            e.PropertyName == nameof(AktiveEinheitViewModel.IstSchnupperDialogSichtbar))
        {
            FokusSetzen();
        }
    }

    private void OnKlickImFenster(object? sender, PointerReleasedEventArgs e)
    {
        // Bei offenem Dialog darf der Cursor in den Dialogfeldern bleiben
        if (!IstDialogOffen)
            FokusSetzen();
    }

    /// <summary>Enter im Teilnehmer-Scanfeld.</summary>
    private async void OnBarcodeKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Return)
            return;

        // Das ViewModel leert das Feld selbst, bevor es auf die Datenbank wartet.
        if (DataContext is AktiveEinheitViewModel vm)
            await vm.BarcodeEingabeBestaetigenCommand.ExecuteAsync(null);

        FokusSetzen();
    }

    /// <summary>Enter im Scanfeld des Dialogs "Trainer hinzufügen".</summary>
    private async void OnTrainerBarcodeKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Return)
            return;

        if (DataContext is AktiveEinheitViewModel vm)
            await vm.TrainerBarcodeBestaetigenCommand.ExecuteAsync(null);

        FokusSetzen();
    }

    /// <summary>
    /// Setzt den Cursor in das Feld, das gerade bedient werden soll.
    /// Läuft verzögert (Background), damit ein gerade geöffneter Dialog schon sichtbar ist.
    /// </summary>
    private void FokusSetzen()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!_angezeigt)
                return;

            string feld = "BarcodeField";
            if (_vm != null)
            {
                if (_vm.IstSchnupperDialogSichtbar)
                    feld = "SchnupperVornameField";
                else if (_vm.IstTrainerDialogSichtbar)
                    feld = "TrainerBarcodeField";
                else if (_vm.IstSucheDialogSichtbar)
                    feld = "SucheNameField";
            }

            this.FindControl<TextBox>(feld)?.Focus();
        }, DispatcherPriority.Background);
    }
}