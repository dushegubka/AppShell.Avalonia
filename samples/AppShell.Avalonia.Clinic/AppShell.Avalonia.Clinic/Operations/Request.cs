namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Records;

public sealed class Request
{
    public Request(int patientId, int version, Step step, string note)
    {
        PatientId = patientId;
        Version = version;
        Step = step;
        Note = note;
    }

    public int PatientId { get; }
    public int Version { get; }
    public Step Step { get; }
    public string Note { get; }
    public DateOnly? Date { get; init; }
    public TimeOnly? Time { get; init; }
    public Group Group { get; init; }
    public int Number { get; init; }
    public bool Verified { get; init; }
}
