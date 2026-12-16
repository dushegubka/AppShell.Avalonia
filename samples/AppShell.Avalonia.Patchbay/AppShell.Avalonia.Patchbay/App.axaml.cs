using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AppShell.Avalonia.Patchbay.Composition;
using AppShell.Avalonia.Patchbay.Inventory;
using AppShell.Avalonia.Patchbay.Planning;
using AppShell.Avalonia.Patchbay.Presentation;
using AppShell.Avalonia.Patchbay.Views;

namespace AppShell.Avalonia.Patchbay;

public sealed class App : Application, IWorkspaceWindows
{
    private readonly PatchPlan _plan = InventoryMap.CreatePlan();

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow(new Workspace(_plan, this));
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime android)
        {
            android.MainViewFactory = () => new MainView(new Workspace(_plan, null));
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = new MainView(new Workspace(_plan, null));
        }

        base.OnFrameworkInitializationCompleted();
    }

    public void Open(Rack rack, bool rear, Rack opposite)
    {
        var workspace = new Workspace(_plan, this, rack.Index, opposite.Index, rear);
        var window = new MainWindow(workspace) { Width = 780, Height = 880, Title = rack.Name };
        window.Show();
    }
}
