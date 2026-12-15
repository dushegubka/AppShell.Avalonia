namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class BriefViewModel
{
    private readonly OverlayContext<Brief, int> _context;

    public BriefViewModel(OverlayContext<Brief, int> context)
    {
        _context = context;
    }

    public Brief Brief => _context.Input;
    public void Open(Mission item) => _context.Complete(item.Id);
    public void Close() => _context.Cancel();
}
