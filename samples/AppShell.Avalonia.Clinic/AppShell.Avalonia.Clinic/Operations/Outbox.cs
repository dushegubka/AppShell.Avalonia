namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Access;

public sealed class Outbox
{
    private const int Capacity = 128;
    private const string AdvanceText = "Демообмен";
    private readonly AuditTrail _audit;
    private readonly List<Envelope> _items = [];
    private int _index;

    internal Outbox(AuditTrail audit)
    {
        _audit = audit;
        foreach (var channel in Enum.GetValues<Channel>())
        {
            Enqueue(channel);
        }
    }

    public int Dropped { get; private set; }

    internal void Enqueue(Channel channel)
    {
        if (_items.Count == Capacity)
        {
            var completed = _items.FindIndex(item => item.Stage == Delivery.Accepted);
            if (completed == -1)
            {
                Dropped++;
                return;
            }

            _items.RemoveAt(completed);
        }

        _items.Add(new Envelope { Id = ++_index, Channel = channel });
    }

    public IReadOnlyList<Envelope> Items(Role role) => Permission.Exchange(role) ? _items.ToArray() : [];

    public event EventHandler? Changed;

    public Status Advance(Role role, int id)
    {
        _audit.Record(role, id, AdvanceText, !Permission.Exchange(role));
        if (!Permission.Exchange(role))
        {
            return Status.Forbidden;
        }

        var index = _items.FindIndex(item => item.Id == id);
        if (index < 0 || _items[index].Stage == Delivery.Accepted)
        {
            return Status.Sequence;
        }

        var previous = _items[index];
        _items[index] = previous with
        {
            Stage = previous.Stage switch
            {
                Delivery.Pending when id % 3 == 1 => Delivery.Failed,
                Delivery.Failed => Delivery.Retry,
                _ => Delivery.Accepted
            }
        };
        Changed?.Invoke(this, EventArgs.Empty);
        return Status.Done;
    }
}
