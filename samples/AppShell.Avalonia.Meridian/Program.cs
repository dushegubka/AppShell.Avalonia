using Avalonia;
using Avalonia.Headless;
using AppShell.Avalonia.Meridian.Verification;

namespace AppShell.Avalonia.Meridian;

internal static class Program
{
    private const string VerifyShutdownOption = "--verify-shutdown";
    internal const string VerifyOption = "--verify";

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is [VerifyShutdownOption])
        {
            return ShutdownProbe.Run();
        }

        var builder = args is [VerifyOption]
            ? AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).WithInterFont()
            : BuildAvaloniaApp();
        return builder.StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
#if DEBUG
        .WithDeveloperTools()
#endif
        .WithInterFont()
        .LogToTrace();
}
