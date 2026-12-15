namespace AppShell.Avalonia.Meridian.Traffic;

public sealed record Handling(Team Team, int Buses, int ExtraMinutes)
{
    private const string North = "Север";
    private const string South = "Юг";
    private const string Reserve = "Резерв";

    public string Name => Team switch
    {
        Team.North => North,
        Team.South => South,
        _ => Reserve
    };
}
