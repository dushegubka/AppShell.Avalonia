using AppShell.Avalonia.SampleApp.Views.Catalog;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using AppShell.Avalonia.SampleApp.Composition;
using AppShell.Avalonia.SampleApp.Views;

namespace AppShell.Avalonia.SampleApp;

public partial class App : global::Avalonia.Application
{
    internal static bool StartWithPlayground { get; set; }
    internal static string? InitialRecipe { get; set; }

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
            var comparison = new SecondWindow(composition, scope.Window);
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var catalog = new CatalogView();
            scope.Window.Content = catalog;
            desktop.MainWindow = scope.Window;
            var closing = false;

            void DeferApplicationClose(object? sender, WindowClosingEventArgs args)
            {
                if (args.Cancel || args.CloseReason != WindowCloseReason.ApplicationShutdown)
                {
                    return;
                }

                args.Cancel = true;
                if (!closing)
                {
                    closing = true;
                    Dispatcher.UIThread.Post(() =>
                    {
                        scope.Window.Close();
                        if (scope.Window.IsVisible)
                        {
                            closing = false;
                        }
                    });
                }
            }

            scope.Window.Closing += DeferApplicationClose;
            scope.Window.Closed += async (_, _) =>
            {
                closing = true;
                try
                {
                    await using var applicationScope = composition;
                    await catalog.DisposeAsync();
                    await comparison.DisposeAsync();
                    await scope.DisposeAsync();
                }
                finally
                {
                    scope.Window.Closing -= DeferApplicationClose;
                    desktop.Shutdown();
                }
            };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
        {
            activity.MainViewFactory = static () => new CatalogView();
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = new CatalogView();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
