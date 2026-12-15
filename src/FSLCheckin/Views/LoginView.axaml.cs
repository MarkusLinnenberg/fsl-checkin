using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using FSLCheckin.ViewModels;

namespace FSLCheckin.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();

        // Fokus auf das Eingabefeld setzen sobald die View geladen ist
        AttachedToVisualTree += (_, _) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                var field = this.FindControl<TextBox>("BarcodeField");
                field?.Focus();
            }, DispatcherPriority.Loaded);
        };
    }

    private async void OnBarcodeKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Return)
        {
            if (DataContext is LoginViewModel vm)
            {
                await vm.BarcodeEingabeBestaetigenCommand.ExecuteAsync(null);
            }

            // Fokus zurücksetzen
            if (sender is TextBox textBox)
            {
                textBox.Text = string.Empty;
                textBox.Focus();
            }
        }
    }
}