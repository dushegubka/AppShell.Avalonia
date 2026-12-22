namespace AppShell.Avalonia.Dispatch.Operations;

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

public sealed class DispatchShift : ObservableObject, IAsyncDisposable
{
    private const string NoteTitle = "Отметка диспетчера";
    private const string OpenedFormat = "Заявка {0} передана на согласование";
    private const string ApprovedFormat = "Заявка {0} согласована";
    private const string RejectedFormat = "Заявка {0} отклонена";
    private const string InitialIssue = "Отправление задержано на 12 минут";
    private const string InitialReason = "Северная · ожидание посадки";
    private const string FreightReason = "Пропуск скоростного поезда";
    private const string RegionalReason = "Смена локомотивной бригады";
    private const int FirstTicket = 408;
    private readonly ObservableCollection<Ticket> _requests = [];
    private readonly ObservableCollection<ShiftEntry> _log = [];
    private readonly ObservableCollection<TrainRun> _runs = [];
    private int _now;
    private PeriodicTimer? _clock;
    private Task _playback = Task.CompletedTask;
    private readonly CancellationTokenSource _shutdown = new();

    public DispatchShift()
    {
        Requests = new ReadOnlyObservableCollection<Ticket>(_requests);
        Runs = new ReadOnlyObservableCollection<TrainRun>(_runs);
        Log = new ReadOnlyObservableCollection<ShiftEntry>(_log);
        Reset();
    }

    public event EventHandler? Changed;
    public IReadOnlyList<Crew> Crews { get; } = Timetable.CreateCrews();
    public ReadOnlyObservableCollection<Ticket> Requests { get; }
    public ReadOnlyObservableCollection<TrainRun> Runs { get; }
    public ReadOnlyObservableCollection<ShiftEntry> Log { get; }
    public int Now => _now;
    public bool Playing => _clock is not null;
    public string Time => Timetable.Clock(Now);
    public int Delayed => _runs.Count(run => run.IsDelayed);
    public int Moving => _runs.Count(run => Now >= run.Start && Now < run.Arrival);

    public TrainRun Find(int number) => _runs.First(run => run.Number == number);
    public bool Pending(int number) => _requests.Any(ticket => ticket.Draft.Run.Number == number);

    public void Step(int delta)
    {
        _now = Math.Clamp(_now + delta, Timetable.Start - 60, Timetable.Start + 105);
        OnPropertyChanged(nameof(Now));
        OnPropertyChanged(nameof(Time));
        OnPropertyChanged(nameof(Moving));
        if (_now == Timetable.Start + 105)
        {
            Pause();
        }
    }

    internal void TogglePlayback()
    {
        if (Playing)
        {
            Pause();
            return;
        }

        if (Now == Timetable.Start + 105)
        {
            Step(-105);
        }

        _clock = new PeriodicTimer(TimeSpan.FromSeconds(3));
        _playback = PlayAsync(_clock, _shutdown.Token);
        OnPropertyChanged(nameof(Playing));
    }

    private async Task PlayAsync(PeriodicTimer timer, CancellationToken token)
    {
        try
        {
            while (await timer.WaitForNextTickAsync(token) && ReferenceEquals(timer, _clock))
            {
                Step(1);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The application owns the single clock shared by its windows.
        }
    }

    internal void Pause()
    {
        if (_clock is { } clock)
        {
            _clock = null;
            clock.Dispose();
            OnPropertyChanged(nameof(Playing));
        }
    }

    public async ValueTask DisposeAsync()
    {
        Pause();
        await _shutdown.CancelAsync();
        await _playback;
        _shutdown.Dispose();
    }

    public void Reset()
    {
        Pause();
        _runs.Clear();
        _requests.Clear();
        _log.Clear();
        foreach (var run in Timetable.CreateRuns(Crews))
        {
            _runs.Add(run);
        }

        _now = Timetable.Start;
        Step(0);
        AddRequest(new Revision(Find(3028), 3, 4, Crews[2], FreightReason), Now - 14);
        AddRequest(new Revision(Find(6307), 5, 2, Crews[3], RegionalReason), Now - 8);
        Record(742, Now - 3, InitialIssue, InitialReason);
        Publish();
    }

    public bool AddNote(TrainRun run, string text)
    {
        if (!ReferenceEquals(Find(run.Number), run) || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        Record(run.Number, Now, NoteTitle, text.Trim());
        return true;
    }

    public Decision Submit(Revision draft)
    {
        var current = Find(draft.Run.Number);
        if (!ReferenceEquals(current, draft.Run))
        {
            return Decision.Expired;
        }

        if (draft.Delay is < 0 or > 60 || draft.Track is < 1 or > 4 || !Crews.Contains(draft.Crew) ||
            string.IsNullOrWhiteSpace(draft.Reason))
        {
            return Decision.Invalid;
        }

        if (Pending(current.Number))
        {
            return Decision.Pending;
        }

        AddRequest(draft, Now);
        Publish();
        return Decision.Submitted;
    }

    public Decision Resolve(Ticket ticket, bool approve)
    {
        var draft = ticket.Draft;
        if (!_requests.Any(candidate => ReferenceEquals(candidate, ticket)) ||
            !ReferenceEquals(Find(draft.Run.Number), draft.Run))
        {
            return Decision.Expired;
        }

        _requests.Remove(ticket);
        if (approve)
        {
            _runs[_runs.IndexOf(draft.Run)] = draft.Run.Apply(draft);
        }

        Record(draft.Run.Number, Now, string.Format(approve ? ApprovedFormat : RejectedFormat, ticket.Code),
            approve ? draft.Change : draft.Reason);
        Publish();
        return approve ? Decision.Approved : Decision.Rejected;
    }

    private void AddRequest(Revision draft, int time)
    {
        var ticket = new Ticket { Draft = draft, SubmittedAt = time, Number = FirstTicket + _log.Count };
        _requests.Insert(0, ticket);
        Record(draft.Run.Number, time, string.Format(OpenedFormat, ticket.Code), draft.Reason);
    }

    private void Record(int number, int time, string text, string detail) =>
        _log.Insert(0, new ShiftEntry { Train = number, Time = Timetable.Clock(time), Text = text, Detail = detail });

    private void Publish()
    {
        OnPropertyChanged(nameof(Delayed));
        OnPropertyChanged(nameof(Moving));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
