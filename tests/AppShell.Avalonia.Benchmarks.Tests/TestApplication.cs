using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(AppShell.Avalonia.Benchmarks.Tests.TestApplication))]

namespace AppShell.Avalonia.Benchmarks.Tests;

public sealed class TestApplication
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions()).WithInterFont();
}
