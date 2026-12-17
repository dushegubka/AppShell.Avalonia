namespace AppShell.Avalonia.Clinic.Operations;

public sealed record Envelope
{
    public required int Id { get; init; }
    public required Channel Channel { get; init; }
    public Delivery Stage { get; init; }
}
