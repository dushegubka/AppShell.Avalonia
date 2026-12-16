namespace AppShell.Avalonia.Patchbay.Presentation;

using global::AppShell.Avalonia.Patchbay.Inventory;

public interface IWorkspaceWindows
{
    void Open(Rack rack, bool rear, Rack opposite);
}
