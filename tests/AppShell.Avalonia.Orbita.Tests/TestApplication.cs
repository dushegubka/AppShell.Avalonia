using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(AppShell.Avalonia.Orbita.Tests.TestApplication))]

namespace AppShell.Avalonia.Orbita.Tests;

public sealed class TestApplication
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions()).WithInterFont();
}
