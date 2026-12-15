namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class FilterViewModel
{
    private readonly OverlayContext<MissionFilter, MissionFilter> _context;

    public FilterViewModel(OverlayContext<MissionFilter, MissionFilter> context)
    {
        _context = context;
    }

    public bool All => _context.Input == MissionFilter.All;
    public bool Active => _context.Input == MissionFilter.Active;
    public bool Completed => _context.Input == MissionFilter.Completed;
    public void Choose(MissionFilter filter) => _context.Complete(filter);
}
