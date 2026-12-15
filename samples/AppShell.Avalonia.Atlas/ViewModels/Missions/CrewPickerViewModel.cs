namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class CrewPickerViewModel
{
    private readonly OverlayContext<CrewMember, CrewMember> _context;

    public CrewPickerViewModel(OverlayContext<CrewMember, CrewMember> context, Expedition expedition)
    {
        _context = context;
        Crew = expedition.Crew;
    }

    public IReadOnlyList<CrewMember> Crew { get; }
    public CrewMember Selected => _context.Input;
    public void Choose(CrewMember member) => _context.Complete(member);
    public void Close() => _context.Cancel();
}
