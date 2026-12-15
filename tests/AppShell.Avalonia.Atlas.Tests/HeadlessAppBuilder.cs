using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(AppShell.Avalonia.Atlas.Tests.HeadlessAppBuilder))]

namespace AppShell.Avalonia.Atlas.Tests;

public sealed class HeadlessAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions())
        .WithInterFont();
}
