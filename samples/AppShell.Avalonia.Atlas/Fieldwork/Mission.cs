namespace AppShell.Avalonia.Atlas.Fieldwork;

public sealed record Mission(int Id, MissionPlan Plan, string? Report = null)
{
    public bool IsComplete => Report is not null;
}
