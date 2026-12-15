namespace AppShell.Avalonia.Meridian.Planning;

using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class Schedule
{
    private readonly Flight[][] _stands;

    internal Schedule(Flight[] flights)
    {
        Flights = Array.AsReadOnly(flights);
        var groups = flights.ToLookup(flight => flight.Gate);
        _stands = TrafficSeed.Gates.Select(gate => groups[gate].OrderBy(flight => flight.Start).ToArray()).ToArray();
    }

    public IReadOnlyList<Flight> Flights { get; }
    public Flight Get(int id) => Flights[id];

    public IEnumerable<Flight> Range(Gate gate, int start, int end)
    {
        var row = _stands[(int)gate];
        var lo = 0;
        var hi = row.Length;
        while (lo < hi)
        {
            var middle = (lo + hi) / 2;
            if (row[middle].End <= start)
            {
                lo = middle + 1;
            }
            else
            {
                hi = middle;
            }
        }

        for (var index = lo; index < row.Length && row[index].Start < end; index++)
        {
            yield return row[index];
        }
    }

    public Proposal Preview(int id, Gate target, Strategy strategy, Handling service)
    {
        var original = Get(id);
        var desired = original with { Gate = target, Service = service };
        var conflicts = Range(target, desired.Start, desired.End).Where(item => item.Id != id).ToArray();
        if (service.ExtraMinutes is < 0 or > 30 || service.Buses is < 1 or > 5 || desired == original)
        {
            return new Proposal(this, conflicts, []);
        }

        var changes = new List<Revision>();
        if (conflicts.Length > 0)
        {
            switch (strategy)
            {
                case Strategy.Relocate:
                    // The displaced flights occupied one gate and therefore cannot overlap one another.
                    foreach (var conflict in conflicts)
                    {
                        var free = FreeGate(conflict, target, id);
                        if (free is null)
                        {
                            return new Proposal(this, conflicts, []);
                        }

                        changes.Add(new Revision(conflict, conflict with { Gate = free.Value }));
                    }

                    break;
                case Strategy.Delay:
                    foreach (var item in _stands[(int)target])
                    {
                        if (item.Start >= desired.End)
                        {
                            break;
                        }

                        if (item.Id != id && item.End > desired.Start)
                        {
                            desired = desired with { Start = item.End };
                        }
                    }

                    break;
                case Strategy.Alternate:
                    var alternate = FreeGate(desired, target, id, original.Gate);
                    if (alternate is null)
                    {
                        return new Proposal(this, conflicts, []);
                    }

                    desired = desired with { Gate = alternate.Value };
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(strategy));
            }
        }

        if (desired.End > TrafficSeed.Days * TrafficSeed.MinutesPerDay)
        {
            return new Proposal(this, conflicts, []);
        }

        changes.Insert(0, new Revision(original, desired));
        return new Proposal(this, conflicts, changes.ToArray());
    }

    private Gate? FreeGate(Flight flight, Gate occupied, int departingId, Gate? except = null)
    {
        foreach (var gate in TrafficSeed.Gates)
        {
            if (gate != occupied && gate != except &&
                !Range(gate, flight.Start, flight.End).Any(other => other.Id != departingId))
            {
                return gate;
            }
        }

        return null;
    }
}
