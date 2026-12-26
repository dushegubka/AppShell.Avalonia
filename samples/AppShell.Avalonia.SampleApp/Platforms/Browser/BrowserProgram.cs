using Avalonia;
using Avalonia.Browser;

namespace AppShell.Avalonia.SampleApp;

internal static class BrowserProgram
{
    public static Task Main()
    {
        App.StartWithPlayground = true;
        return AppBuilder.Configure<App>()
            .WithInterFont()
            .StartBrowserAppAsync("out");
    }
}
