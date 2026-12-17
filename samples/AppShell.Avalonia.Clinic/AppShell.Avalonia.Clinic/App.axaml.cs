using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AppShell.Avalonia.Clinic.Access;
using AppShell.Avalonia.Clinic.Composition;
using AppShell.Avalonia.Clinic.Operations;
using AppShell.Avalonia.Clinic.Presentation;
using AppShell.Avalonia.Clinic.Views;

namespace AppShell.Avalonia.Clinic;

public sealed class App : Application, IWindows
{
    private readonly ClinicStore _store = new();

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow(new Workspace(_store, Role.Psychiatrist, this));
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

    public void Open(Role role)
    {
        var window = new MainWindow(new Workspace(_store, role, this))
        {
            Width = 1080,
            Height = 820,
            Title = Workplace.For(role).Name
        };
        window.Show();
    }
}
