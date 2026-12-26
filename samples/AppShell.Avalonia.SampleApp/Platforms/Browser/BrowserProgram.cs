using Avalonia;
using Avalonia.Browser;
using AppShell.Avalonia.SampleApp.Localization;

namespace AppShell.Avalonia.SampleApp;

internal static class BrowserProgram
{
    public static Task Main(string[] args)
    {
        App.StartWithPlayground = true;
        if (args is [var slug, var language])
        {
            App.InitialRecipe = slug;
            Strings.English = language == "en";
        }
        return AppBuilder.Configure<App>()
            .WithInterFont()
            .StartBrowserAppAsync("out");
    }
}
