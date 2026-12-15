namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using global::AppShell.Avalonia.Overlays.Results;

public sealed class UndoViewModel
{
    private readonly OverlayContext<string, bool> _context;

    public UndoViewModel(OverlayContext<string, bool> context)
    {
        _context = context;
    }

    public string Title => _context.Input;
    public void Undo() => _context.Complete(true);
}
