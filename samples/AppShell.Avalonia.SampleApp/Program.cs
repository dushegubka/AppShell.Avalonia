using Avalonia;
using Avalonia.Headless;
using AppShell.Avalonia.SampleApp.Verification;

namespace AppShell.Avalonia.SampleApp;

internal static class Program
{
    private const string CatalogOption = "--verify-catalog";
    private const string VerifyOption = "--verify";
    private const string VerifyShutdownOption = "--verify-shutdown";
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is [CatalogOption])
        {
            AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
            try
            {
                CatalogVerification.Run();
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
            return 0;
        }

        if (args is [VerifyOption])
        {
            AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
            SampleVerification.Run();
            return 0;
        }

        if (args is [VerifyShutdownOption])
        {
            return DesktopShutdownVerification.Run();
        }

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
