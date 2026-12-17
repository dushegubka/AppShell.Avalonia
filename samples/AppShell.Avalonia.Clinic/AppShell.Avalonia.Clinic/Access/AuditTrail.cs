namespace AppShell.Avalonia.Clinic.Access;

internal sealed class AuditTrail
{
    private const int Capacity = 4096;
    private readonly Queue<AuditEvent> _events = new();
    public int Total { get; private set; }

    internal void Record(Role role, int id, string operation, bool denied = false)
    {
        if (_events.Count == Capacity)
        {
            _events.Dequeue();
        }

        _events.Enqueue(new AuditEvent
        {
            Sequence = ++Total, By = role, Operation = operation, Subject = id, Denied = denied
        });
    }

    internal IReadOnlyList<AuditEvent> Read(Role role) =>
        role == Role.Security ? _events.Reverse().ToArray() : [];
}
