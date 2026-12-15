using Avalonia;
using FSLCheckin.Helpers;

namespace FSLCheckin;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // "--demo": eigene Datenbank mit Beispieldaten, die echten Daten bleiben unberührt
        DatabasePathProvider.DemoModus =
            args.Any(a => string.Equals(a, "--demo", StringComparison.OrdinalIgnoreCase));

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}