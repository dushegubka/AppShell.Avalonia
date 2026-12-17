namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class StockLedger
{
    private const string InitialLot = "Партия Д-17";

    private readonly List<StockMovement> _records =
    [
        new() { Lot = InitialLot, Units = 48, Expires = new DateOnly(2027, 12, 1) }
    ];

    public int Version => _records.Count - 1;
    public int Balance { get; private set; } = 48;

    internal Status Receive(Role role, Request request)
    {
        if (role != Role.Nurse || request.PatientId != 0)
        {
            return Status.Forbidden;
        }

        if (request.Version != Version)
        {
            return Status.Stale;
        }

        if (request.Number is < 1 or > 1000 || string.IsNullOrWhiteSpace(request.Note))
        {
            return Status.Required;
        }

        if (request.Date is not { } date || date <= DemoCalendar.Today)
        {
            return Status.InvalidDate;
        }

        _records.Add(new StockMovement { Lot = request.Note.Trim(), Units = request.Number, Expires = date });
        Balance += request.Number;
        return Status.Done;
    }

    internal void Dispense(int patient)
    {
        var lot = _records.GroupBy(item => (item.Lot, item.Expires)).Where(group => group.Sum(row => row.Units) > 0)
            .OrderBy(group => group.Key.Expires).First().Key;
        _records.Add(new StockMovement { Lot = lot.Lot, Units = -1, Patient = patient, Expires = lot.Expires });
        Balance--;
    }

    public IReadOnlyList<StockMovement> Journal(Role role) =>
        role is Role.Nurse or Role.Head ? _records.AsEnumerable().Reverse().ToArray() : [];
}
