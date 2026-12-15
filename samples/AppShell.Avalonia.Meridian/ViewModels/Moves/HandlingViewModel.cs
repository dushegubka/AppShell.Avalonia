namespace AppShell.Avalonia.Meridian.ViewModels.Moves;

using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class HandlingViewModel : Bindable
{
    private readonly OverlayContext<Handling, Handling> _context;
    private Team _team;

    public HandlingViewModel(OverlayContext<Handling, Handling> context)
    {
        _context = context;
        _team = context.Input.Team;
        Buses = context.Input.Buses;
        Extra = context.Input.ExtraMinutes;
    }

    public decimal Buses { get; set; }
    public decimal Extra { get; set; }
    public bool North => _team == Team.North;
    public bool South => _team == Team.South;
    public bool Reserve => _team == Team.Reserve;

    public void Pick(Team team)
    {
        _team = team;
        Notify(nameof(North));
        Notify(nameof(South));
        Notify(nameof(Reserve));
    }

    public void Save() => _context.Complete(new Handling(_team, (int)Buses, (int)Extra));
    public void Cancel() => _context.Cancel();
}
