using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AppShell.Avalonia.SampleApp.Composition;

namespace AppShell.Avalonia.SampleApp;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var composition = new SampleComposition();
            var scope = composition.CreateWindow();
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            desktop.MainWindow = scope.Window;
            scope.Window.Closed += async (_, _) =>
            {
                try
                {
                    await using var applicationScope = composition;
                    await scope.DisposeAsync();
                }
                finally
                {
                    desktop.Shutdown();
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}