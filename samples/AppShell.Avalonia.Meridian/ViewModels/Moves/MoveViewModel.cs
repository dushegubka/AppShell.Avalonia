namespace AppShell.Avalonia.Meridian.ViewModels.Moves;

using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class MoveViewModel : Bindable
{
    private const string DiscardPrompt = "Отменить подготовленный перенос и закрыть форму?";
    private readonly OverlayContext<MoveInput, Proposal> _context;
    private readonly DispatchBoard _board;
    private Schedule _source;
    private Gate _target;
    private Strategy _strategy;
    private Handling _service;
    private Proposal _proposal;
    private Decision? _issue;
    private bool _comparing;

    public MoveViewModel(OverlayContext<MoveInput, Proposal> context, DispatchBoard board)
    {
        _context = context;
        _board = board;
        _source = board.Snapshot;
        _target = context.Input.Target;
        _service = Flight.Service;
        _proposal = Preview();
        _context.CanDismissAsync = ConfirmDismiss;
    }

    public Flight Flight => _source.Get(_context.Input.FlightId);
    public IReadOnlyList<Gate> Gates => TrafficSeed.Gates;

    public Gate Target
    {
        get => _target;
        set
        {
            if (Set(ref _target, value))
            {
                Recalculate();
            }
        }
    }

    public Proposal Plan => _proposal;
    public bool HasConflicts => Plan.Conflicts.Count != 0;
    public bool Relocate => _strategy == Strategy.Relocate;
    public bool Delay => _strategy == Strategy.Delay;
    public bool Alternate => _strategy == Strategy.Alternate;
    public Handling Service => _service;
    public bool Comparing => _comparing;
    public Decision? Issue => _issue;
    public bool Stale => Issue == Decision.Stale;
    public bool Offline => Issue == Decision.Offline;
    public DispatchBoard Board => _board;

    public void Resolve(Strategy strategy)
    {
        _strategy = strategy;
        Notify(nameof(Relocate));
        Notify(nameof(Delay));
        Notify(nameof(Alternate));
        Recalculate();
    }

    public void Compare()
    {
        if (Plan.CanApply)
        {
            Set(ref _comparing, true, nameof(Comparing));
        }
    }

    public void Edit() => Set(ref _comparing, false, nameof(Comparing));

    public async Task EditHandling()
    {
        var result = await _context.ShowChildAsync(AppShellOverlays.Handling, Service, ModalPresentation.Dialog);
        if (result is OverlayResult<Handling>.Completed accepted)
        {
            Set(ref _service, accepted.Value, nameof(Service));
            Recalculate();
        }
    }

    public void Reload()
    {
        var prior = Flight.Service;
        _source = _board.Snapshot;
        var latest = Flight.Service;
        var rebased = new Handling(
            Service.Team == prior.Team ? latest.Team : Service.Team,
            Service.Buses == prior.Buses ? latest.Buses : Service.Buses,
            Service.ExtraMinutes == prior.ExtraMinutes ? latest.ExtraMinutes : Service.ExtraMinutes);
        Set(ref _service, rebased, nameof(Service));
        Notify(nameof(Flight));
        Edit();
        Recalculate();
    }

    public void Apply()
    {
        if (!Comparing)
        {
            return;
        }

        var result = _board.Apply(Plan);
        if (result == Decision.Accepted)
        {
            _context.Complete(Plan);
            return;
        }

        ShowIssue(result);
    }

    public void Cancel() => _context.Cancel();

    private ValueTask<bool> ConfirmDismiss(OverlayDismissRequest request) =>
        Service != Flight.Service || Target != _context.Input.Target || !Relocate
            ? new ValueTask<bool>(request.ConfirmAsync(DiscardPrompt))
            : ValueTask.FromResult(true);

    private void Recalculate()
    {
        Set(ref _proposal, Preview(), nameof(Plan));
        Notify(nameof(HasConflicts));
        ShowIssue(null);
    }

    private void ShowIssue(Decision? issue)
    {
        Set(ref _issue, issue, nameof(Issue));
        Notify(nameof(Stale));
        Notify(nameof(Offline));
    }

    private Proposal Preview() => _source.Preview(Flight.Id, Target, _strategy, Service);
}
