namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using global::AppShell.Avalonia.Overlays.Results;

public sealed class DiscardViewModel
{
    private readonly OverlayContext<string, bool> _context;

    public DiscardViewModel(OverlayContext<string, bool> context)
    {
        _context = context;
    }

    public string Title => _context.Input;
    public void Stay() => _context.Complete(false);
    public void Discard() => _context.Complete(true);
}
