using Avalonia;
using Avalonia.Controls;
using AppShell.Avalonia.Navigation.Session;
using AppShell.Avalonia.Navigation.Windows;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AppShell.Avalonia.Clinic.Access;
using AppShell.Avalonia.Clinic.Composition;
using AppShell.Avalonia.Clinic.Operations;
using AppShell.Avalonia.Clinic.Presentation;
using AppShell.Avalonia.Clinic.Views;

namespace AppShell.Avalonia.Clinic;

public sealed class App : Application
{
    private ShellWindows<Role>? _windows;
    private readonly ClinicStore _store = new();

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _windows = new ShellWindows<Role>(CreateWindow, ClinicNavigation.CreateSession);
            desktop.MainWindow = new MainWindow(new Workspace(_store, Role.Psychiatrist, _windows));
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime android)
        {
            android.MainViewFactory = () => new MainView(new Workspace(_store, Role.Psychiatrist, null));
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = new MainView(new Workspace(_store, Role.Psychiatrist, null));
        }

        base.OnFrameworkInitializationCompleted();
    }

    private Window CreateWindow(Role role, AppShellSession session)
    {
        return new MainWindow(new Workspace(_store, role, _windows, session))
        {
            Width = 1080,
            Height = 820,
            Title = Workplace.For(role).Name
        };
    }
}
