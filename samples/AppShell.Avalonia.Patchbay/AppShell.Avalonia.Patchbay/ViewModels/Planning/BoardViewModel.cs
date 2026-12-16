namespace AppShell.Avalonia.Patchbay.ViewModels.Planning;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;

public sealed partial class BoardViewModel : ViewModelBase, IDisposable
{
    private readonly PatchPlan _plan;
    private int? _preview;
    private LooseEnd? _active;
    private bool _choosing;

    public BoardViewModel(PatchPlan plan)
    {
        _plan = plan;
        Selected = plan.Current.FirstOrDefault()?.A ?? new PortId(0, 0, 1);
        Drafts = plan.Drafts.ToArray();
        _plan.Changed += OnPlanChanged;
        Refresh();
    }

    public event EventHandler? Changed;
    public IReadOnlyList<Fiber> Lines { get; private set; } = [];
    public IReadOnlyList<LooseEnd> Drafts { get; private set; } = [];
    public IReadOnlyList<PatchStep> Steps => _plan.Steps;
    public int Version => _plan.Version;
    public PortId Selected { get; private set; }
    public PortInfo Info { get; private set; } = null!;
    public LooseEnd? Active => _active;
    private const string SummaryFormat = "План  ·  {0}";
    private const string PositionFormat = "Шаг  {0} / {1}";
    public string Summary => string.Format(SummaryFormat, Steps.Count + Drafts.Count);
    public string Position => string.Format(PositionFormat, Index, Steps.Count);
    public bool CanRewind => Index > 0;
    public bool Choosing => _choosing;
    public bool HasActive => Active is not null;
    public string SourceText => Active?.Source.ToString() ?? string.Empty;
    public bool Picking => _choosing || _active is not null;
    public bool Previewing => _preview.HasValue;
    public int Index => _preview ?? Steps.Count;
    public bool HasSteps => Steps.Count > 0;
    public bool HasWork => Steps.Count + Drafts.Count != 0;
    public bool CanUndo => Steps.Count > 0 && !Previewing;
    public bool CanCommit => CanUndo && Drafts.Count == 0;
    public bool HasDrafts => Drafts.Count != 0;

    [ObservableProperty] public partial Jacket Color { get; set; } = Jacket.Mint;

    [ObservableProperty] public partial string Hint { get; private set; } = PlanText.Inspect;

    public PortInfo Describe(PortId port)
    {
        var line = Lines.FirstOrDefault(item => item.Contains(port));
        return new PortInfo(port, line, line != _plan.Current.FirstOrDefault(item => item.Contains(port)));
    }

    public void Select(PortId port)
    {
        if (port.IsValid)
        {
            Selected = port;
            Refresh();
        }
    }

    public bool Drop(PortId source, PortId target, int version)
    {
        if (Picking || Previewing || !Succeeded(_plan.Drop(source, target, Color, version)))
        {
            return false;
        }

        Select(target);
        Hint = PlanText.Linked;
        return true;
    }

    public void Pick(PortId port)
    {
        if (!port.IsValid)
        {
            return;
        }

        if (Previewing || !Picking)
        {
            Select(port);
            return;
        }

        if (_active is null)
        {
            Start(port, false);
            return;
        }

        if (Succeeded(_plan.Finish(_active.Source, port)))
        {
            _active = null;
            Select(port);
            Hint = PlanText.Linked;
        }
    }

    [RelayCommand]
    public void Begin()
    {
        _preview = null;
        _active = null;
        _choosing = true;
        Refresh();
    }

    [RelayCommand]
    private void Connect() => Start(Selected, false);

    [RelayCommand]
    private void Move() => Start(Selected, true);

    private void Start(PortId port, bool move)
    {
        if (Previewing)
        {
            return;
        }

        if (Succeeded(move ? _plan.Move(port) : _plan.Start(port, Color)))
        {
            _choosing = false;
            _active = Drafts[^1];
            Color = _active.Jacket;
            Select(_active.Source);
        }
    }

    [RelayCommand]
    public void Disconnect()
    {
        if (!Previewing && Succeeded(_plan.Disconnect(Selected)))
        {
            Hint = PlanText.Disconnected;
        }
    }

    [RelayCommand]
    public void Park()
    {
        var parked = _active is not null;
        _active = null;
        _choosing = false;
        Refresh();
        if (parked)
        {
            Hint = PlanText.Parked;
        }
    }

    [RelayCommand]
    public void Resume(LooseEnd draft)
    {
        if (Previewing || !Drafts.Contains(draft))
        {
            return;
        }

        _preview = null;
        _choosing = false;
        _active = draft;
        Color = draft.Jacket;
        Select(draft.Source);
    }

    [RelayCommand]
    public void Discard(LooseEnd draft)
    {
        if (!Previewing && Drafts.Contains(draft) && Succeeded(_plan.Cancel(draft.Source)))
        {
            Hint = PlanText.Dropped;
        }
    }

    [RelayCommand]
    public void Undo()
    {
        if (CanUndo && Succeeded(_plan.Undo()))
        {
            Hint = PlanText.Undo;
        }
    }

    [RelayCommand]
    public void Jump(int step)
    {
        _active = null;
        _choosing = false;
        _preview = step < 0 || step >= Steps.Count ? null : step;
        Refresh();
    }

    [RelayCommand]
    private void Baseline() => Jump(0);

    [RelayCommand]
    private void Latest() => Jump(-1);

    [RelayCommand]
    private void Previous() => Jump(Math.Max(0, Index - 1));

    [RelayCommand]
    private void Next() => Jump(Index + 1);

    public bool Commit(int version)
    {
        if (!Succeeded(_plan.Commit(version)))
        {
            return false;
        }

        Hint = PlanText.Committed;
        return true;
    }

    public void Dispose() => _plan.Changed -= OnPlanChanged;

    private bool Succeeded(Outcome result)
    {
        if (result == Outcome.Accepted)
        {
            return true;
        }

        Hint = PlanText.Explain(result);
        return false;
    }

    private void OnPlanChanged(object? sender, EventArgs args)
    {
        Drafts = _plan.Drafts.ToArray();
        if (_active is not null && !Drafts.Contains(_active))
        {
            _active = null;
        }

        if (_preview >= Steps.Count)
        {
            _preview = null;
        }

        Refresh();
    }

    private void Refresh()
    {
        Lines = _preview.HasValue ? _plan.At(Index) : _plan.Projected;
        Info = Describe(Selected);
        Hint = Previewing ? PlanText.Preview :
            _active is not null ? PlanText.Target :
            _choosing ? PlanText.Start : PlanText.Inspect;
        OnPropertyChanged(string.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
