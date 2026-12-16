namespace AppShell.Avalonia.Orbita;

using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Markup.Xaml;
using global::AppShell.Avalonia.Orbita.Presentation;
using global::AppShell.Avalonia.Orbita.ViewModels;
using global::AppShell.Avalonia.Orbita.Views;
using global::AppShell.Avalonia.Navigation.Session;

public sealed class App : global::Avalonia.Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public static MainView CreateWorkspace()
    {
        var session = new AppShellSession();
        return new MainView(session, new MainViewModel(new WorkspaceNavigation(session)));
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { Content = CreateWorkspace() };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime mobile)
        {
            mobile.MainViewFactory = CreateWorkspace;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
