using global::Avalonia;
using global::Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(AppShell.Avalonia.Tests.HeadlessAppBuilder))]

namespace AppShell.Avalonia.Tests;

public sealed class HeadlessAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
