namespace AppShell.Avalonia.Clinic.Access;

public sealed record AuditEvent
{
    public required int Sequence { get; init; }
    public required Role By { get; init; }
    public required string Operation { get; init; }
    public required int Subject { get; init; }
    public required bool Denied { get; init; }
}
