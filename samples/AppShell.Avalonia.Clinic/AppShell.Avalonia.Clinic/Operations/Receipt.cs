namespace AppShell.Avalonia.Clinic.Operations;

public sealed class Receipt
{
    public Receipt(Status status, int patientId = 0)
    {
        Status = status;
        PatientId = patientId;
    }

    public Status Status { get; }
    public int PatientId { get; }
    public bool Success => Status == Status.Done;
}
