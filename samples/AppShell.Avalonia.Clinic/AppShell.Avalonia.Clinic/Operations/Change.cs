namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Access;

public sealed class Change : EventArgs
{
    public Change(int patientId, Step step, Role role)
    {
        PatientId = patientId;
        Step = step;
        By = role;
    }

    public int PatientId { get; }
    public Step Step { get; }
    public Role By { get; }
}
