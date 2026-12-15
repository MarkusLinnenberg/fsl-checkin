using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using FSLCheckin.ViewModels.Admin;

namespace FSLCheckin.Views.Admin;

public partial class AdminLoginView : UserControl
{
    public AdminLoginView()
    {
        InitializeComponent();

        // Cursor direkt ins Passwortfeld setzen, sobald die Ansicht sichtbar ist
        AttachedToVisualTree += (_, _) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                this.FindControl<TextBox>("PasswortField")?.Focus();
            }, DispatcherPriority.Loaded);
        };
    }

    /// <summary>
    /// Enter in einem der Passwortfelder.
    /// Bei der Ersteinrichtung springt Enter im ersten Feld erst ins zweite Feld.
    /// </summary>
    private async void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Return)
            return;

        if (DataContext is not AdminLoginViewModel vm)
            return;

        if (vm.IstErsteinrichtung && sender is TextBox feld && feld.Name == "PasswortField")
        {
            this.FindControl<TextBox>("WiederholungField")?.Focus();
            return;
        }

        await vm.PasswortBestaetigenCommand.ExecuteAsync(null);
    }
}