using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(AppShell.Avalonia.Inventory.Tests.HeadlessBuilder))]

namespace AppShell.Avalonia.Inventory.Tests;

public static class HeadlessBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
