using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AppShell.Avalonia.Dispatch.Composition;
using AppShell.Avalonia.Dispatch.Views;
using AppShell.Avalonia.Navigation.Windows;
using Microsoft.Extensions.DependencyInjection;

namespace AppShell.Avalonia.Dispatch;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            StartDesktop(desktop);
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime mobile)
        {
            var services = DispatchServices.Create();
            mobile.MainViewFactory = () => CreateMobileView(services);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainView CreateMobileView(ServiceProvider services)
    {
        var scope = services.CreateAsyncScope();
        var view = scope.ServiceProvider.GetRequiredService<MainView>();
        view.AttachedToVisualTree += Attach;

        void Attach(object? sender, VisualTreeAttachmentEventArgs args)
        {
            if (TopLevel.GetTopLevel(view) is { } top)
            {
                view.AttachedToVisualTree -= Attach;
                top.Closed += async (_, _) => await scope.DisposeAsync();
            }
        }

        return view;
    }

    private static void StartDesktop(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var services = DispatchServices.Create();
        var scope = services.CreateAsyncScope();
        var main = scope.ServiceProvider.GetRequiredService<MainWindow>();
        desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        desktop.MainWindow = main;
        main.Closed += async (_, _) =>
        {
            try
            {
                await using var applicationScope = services;
                await using var mainScope = scope;
                foreach (var other in desktop.Windows.OfType<MainWindow>().Where(window => window != main).ToArray())
                {
                    var closed = other.WhenShellWindowClosedAsync();
                    other.Close();
                    await closed;
                }
            }
            finally
            {
                desktop.Shutdown();
            }
        };
    }
}
