using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace FSLCheckin.Views;

/// <summary>
/// Meldungsfenster für Startfehler (z. B. Speicherort nicht beschreibbar).
/// Bewusst ohne XAML und ohne Datenbankzugriff, damit es immer funktioniert.
/// </summary>
public class StartFehlerWindow : Window
{
    public StartFehlerWindow(string meldung, string datenbankPfad, string quelle)
    {
        Title = "FSL-Checkin – Start nicht möglich";
        Width = 640;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var beenden = new Button
        {
            Content = "Programm beenden",
            HorizontalAlignment = HorizontalAlignment.Right,
            Padding = new Thickness(15, 8),
            FontSize = 14
        };
        beenden.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(25),
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "Das Programm kann nicht gestartet werden.", FontSize = 22, FontWeight = FontWeight.Bold },
                new TextBlock { Text = meldung, FontSize = 15, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = "Bitte den Administrator des Vereins informieren.", FontSize = 15 },
                new TextBlock { Text = "Technische Angaben:", FontSize = 13, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 10, 0, 0) },
                new TextBox { Text = datenbankPfad, IsReadOnly = true, FontSize = 13 },
                new TextBlock { Text = "Festgelegt durch: " + quelle, FontSize = 13 },
                beenden
            }
        };
    }
}