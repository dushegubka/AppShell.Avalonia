namespace AppShell.Avalonia.Meridian.ViewModels.Apron;

using global::AppShell.Avalonia.Meridian.Traffic;

public sealed record Stand(Gate Gate, Flight? Flight, bool Selected)
{
    public bool Occupied => Flight is not null;
    public bool South => Gate >= Gate.B01;
    public int X => 87 + (int)Gate % 5 * 168;
    public int Y => South ? 258 : 44;
}
