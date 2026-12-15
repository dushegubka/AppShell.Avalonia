namespace AppShell.Avalonia.Meridian.ViewModels.Moves;

using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Meridian.Planning;

public sealed class UndoViewModel
{
    private readonly OverlayContext<Proposal, bool> _context;

    public UndoViewModel(OverlayContext<Proposal, bool> context)
    {
        _context = context;
    }

    public Revision Change => _context.Input.Changes[0];
    public int Count => _context.Input.Count;
    public void Undo() => _context.Complete(true);
}
