using Avalonia;

namespace AppShell.Avalonia.Patchbay.Windows;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseWin32()
        .With(new Win32PlatformOptions { OverlayPopups = true })
        .UseSkia()
        .UseHarfBuzz()
        .WithInterFont()
#if DEBUG
        .WithDeveloperTools()
#endif
        .LogToTrace();
}
