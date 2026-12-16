namespace AppShell.Avalonia.Patchbay.Planning;

using global::AppShell.Avalonia.Patchbay.Inventory;

/// <summary>One offline installation shared by the windows. Each window chooses its own preview step.</summary>
public sealed class PatchPlan
{
    public const int MaxSteps = 64;
    private readonly List<LooseEnd> _drafts = [];
    private readonly List<PatchStep> _steps = [];
    private int _nextId;

    public PatchPlan(IEnumerable<Fiber> current)
    {
        Current = current.ToArray();
        Projected = Current;
        _nextId = Current.Select(line => line.Id).DefaultIfEmpty().Max() + 1;
    }

    public event EventHandler? Changed;
    public int Version { get; private set; }
    public IReadOnlyList<LooseEnd> Drafts => _drafts;
    public IReadOnlyList<PatchStep> Steps => _steps;
    public IReadOnlyList<Fiber> Current { get; private set; }
    public IReadOnlyList<Fiber> Projected { get; private set; }

    public IReadOnlyList<Fiber> At(int step)
    {
        if (step <= 0)
        {
            return Current;
        }

        if (step >= _steps.Count)
        {
            return Projected;
        }

        return Replay(step);
    }

    public Outcome Start(PortId port, Jacket jacket)
    {
        var state = Availability(port);
        if (state != Outcome.Accepted)
        {
            return state;
        }

        if (_steps.Count + _drafts.Count >= MaxSteps)
        {
            return Outcome.Capacity;
        }

        _drafts.Add(new LooseEnd(port, jacket, null));
        return Notify();
    }

    public Outcome Move(PortId end)
    {
        var original = Projected.FirstOrDefault(line => line.Contains(end));
        if (original is null)
        {
            return Outcome.Missing;
        }

        if (Reserved(end))
        {
            return Outcome.Reserved;
        }

        if (_steps.Count + _drafts.Count >= MaxSteps)
        {
            return Outcome.Capacity;
        }

        _drafts.Add(new LooseEnd(original.Other(end), original.Jacket, original));
        return Notify();
    }

    public Outcome Drop(PortId source, PortId target, Jacket color, int version)
    {
        if (Version != version)
        {
            return Outcome.Changed;
        }

        if (!source.IsValid || source == target)
        {
            return !source.IsValid ? Outcome.Missing : Outcome.Loop;
        }

        if (Reserved(source))
        {
            return Outcome.Reserved;
        }

        if (_steps.Count + _drafts.Count >= MaxSteps)
        {
            return Outcome.Capacity;
        }

        var state = Availability(target);
        if (state != Outcome.Accepted)
        {
            return state;
        }

        var before = Projected.FirstOrDefault(line => line.Contains(source));
        var after = before is null
            ? new Fiber(_nextId++, source, target, color)
            : new Fiber(before.Id, before.Other(source), target, before.Jacket);
        return Stage(new PatchStep(before, after));
    }

    public Outcome Finish(PortId source, PortId target)
    {
        var draft = _drafts.Find(item => item.Source == source);
        if (draft is null)
        {
            return Outcome.Missing;
        }

        if (source == target)
        {
            return Outcome.Loop;
        }

        var state = Availability(target);
        if (state != Outcome.Accepted)
        {
            return state;
        }

        _drafts.Remove(draft);
        var next = new Fiber(draft.Original?.Id ?? _nextId++, source, target, draft.Jacket);
        return Stage(new PatchStep(draft.Original, next));
    }

    public Outcome Cancel(PortId source) =>
        _drafts.RemoveAll(item => item.Source == source) == 0 ? Outcome.Missing : Notify();

    public Outcome Disconnect(PortId port)
    {
        if (Reserved(port))
        {
            return Outcome.Reserved;
        }

        if (_steps.Count + _drafts.Count >= MaxSteps)
        {
            return Outcome.Capacity;
        }

        var line = Projected.FirstOrDefault(item => item.Contains(port));
        return line is null ? Outcome.Missing : Stage(new PatchStep(line, null));
    }

    public Outcome Undo()
    {
        if (_steps.Count == 0)
        {
            return Outcome.Missing;
        }

        var last = _steps[^1];
        if (Protected(last.Before) || Protected(last.After))
        {
            return Outcome.Reserved;
        }

        _steps.RemoveAt(_steps.Count - 1);
        Projected = Replay(_steps.Count);
        return Notify();
    }

    public Outcome Commit(int? version = null)
    {
        if (version.HasValue && version != Version)
        {
            return Outcome.Changed;
        }

        if (_drafts.Count != 0)
        {
            return Outcome.Unfinished;
        }

        if (_steps.Count == 0)
        {
            return Outcome.Missing;
        }

        Current = Projected;
        _steps.Clear();
        return Notify();
    }

    private Outcome Availability(PortId port)
    {
        if (!port.IsValid)
        {
            return Outcome.Missing;
        }

        if (Reserved(port))
        {
            return Outcome.Reserved;
        }

        return Projected.Any(line => line.Contains(port)) ? Outcome.Occupied : Outcome.Accepted;
    }

    private bool Protected(Fiber? line) => line is not null && (Reserved(line.A) || Reserved(line.B));
    private bool Reserved(PortId port) => _drafts.Exists(item => item.Holds(port));

    private Outcome Stage(PatchStep step)
    {
        _steps.Add(step);
        var result = Projected.ToList();
        step.Apply(result);
        Projected = result;
        return Notify();
    }

    private IReadOnlyList<Fiber> Replay(int count)
    {
        var result = Current.ToList();
        for (var index = 0; index < count; index++)
        {
            _steps[index].Apply(result);
        }

        return result;
    }

    private Outcome Notify()
    {
        Version++;
        Changed?.Invoke(this, EventArgs.Empty);
        return Outcome.Accepted;
    }
}
