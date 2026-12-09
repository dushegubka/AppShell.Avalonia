namespace AppShell.Avalonia.SampleApp;

using global::Avalonia;
using global::Avalonia.Headless;

internal static class Program
{
    private const string VerifyOption = "--verify";

    [STAThread]
    private static int Main(string[] args)
    {
        var application = AppBuilder.Configure<SampleApplication>();
        if (args is [VerifyOption])
        {
            application.UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
            SampleVerification.Run();
            return 0;
        }

        return application
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args);
    }
}
