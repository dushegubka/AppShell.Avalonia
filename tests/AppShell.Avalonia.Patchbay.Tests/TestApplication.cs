using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(AppShell.Avalonia.Patchbay.Tests.TestApplication))]

namespace AppShell.Avalonia.Patchbay.Tests;

public sealed class TestApplication
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions())
        .WithInterFont();
}
