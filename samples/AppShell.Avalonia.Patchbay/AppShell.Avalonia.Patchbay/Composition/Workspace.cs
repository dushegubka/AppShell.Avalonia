namespace AppShell.Avalonia.Patchbay.Composition;

using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.Presentation;
using global::AppShell.Avalonia.Patchbay.ViewModels;

public sealed class Workspace : IAsyncDisposable
{
    private bool _disposed;

    public Workspace(PatchPlan plan, IWorkspaceWindows? windows, int left = 0, int right = 1, bool rear = false)
    {
        Session = new AppShellSession();
        Model = new MainViewModel(plan, new DeskNavigation(Session), windows,
            InventoryMap.Racks[left], InventoryMap.Racks[right], rear);
    }

    public static Workspace Create() => new(InventoryMap.CreatePlan(), null);
    public AppShellSession Session { get; }
    public MainViewModel Model { get; }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await Model.DisposeAsync();
        await Session.DisposeAsync();
    }
}
