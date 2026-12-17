namespace AppShell.Avalonia.Clinic.Operations;

public sealed record Job
{
    public required int PatientId { get; init; }
    public required Step Action { get; init; }
    public required DateOnly Due { get; init; }
    public string Label => Procedure.For(Action).Label;
}
