namespace AppShell.Avalonia.Clinic.ViewModels.Forms;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;

public sealed record EditContext
{
    public required ClinicStore Clinic { get; init; }
    public required Role Role { get; init; }
    public Patient? Patient { get; init; }
    public Step? Kind { get; init; }
    public int Version { get; init; }
    public string Text { get; init; } = "";
    public int? Reference { get; init; }
}
