namespace AppShell.Avalonia.Atlas.Fieldwork;

public sealed record Brief(string Title, string Subtitle, string Description, IReadOnlyList<Mission> Missions);
