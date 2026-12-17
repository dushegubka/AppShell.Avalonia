namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Access;

public sealed record Employee
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required Role Role { get; init; }
    public required string Unit { get; init; }
    public bool Away { get; init; }
    public int? Substitute { get; init; }
    public int Area => (Id - 1) % 40 + 1;
    public DateOnly Certificate => new(2027 + Id % 4, Id % 12 + 1, 15);
}
