namespace AppShell.Avalonia.Atlas.Fieldwork;

using System.Collections.ObjectModel;
using System.ComponentModel;

public sealed class Expedition : INotifyPropertyChanged
{
    private const string Planned = "Создано задание";
    private const string Filed = "Принят отчёт";
    private const string Reopened = "Задание возвращено в работу";
    private readonly ObservableCollection<Mission> _missions = new(Survey.Missions());
    private readonly ObservableCollection<Signal> _signals = new(Survey.Signals());
    private readonly ObservableCollection<LogEntry> _log = [];
    private int _lastId;

    public Expedition()
    {
        Missions = new ReadOnlyObservableCollection<Mission>(_missions);
        Signals = new ReadOnlyObservableCollection<Signal>(_signals);
        Log = new ReadOnlyObservableCollection<LogEntry>(_log);
        _lastId = _missions.Max(item => item.Id);
        foreach (var mission in _missions)
        {
            _log.Add(new LogEntry(mission.Id, mission.IsComplete ? Filed : Planned, mission.Plan));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public IReadOnlyList<CrewMember> Crew => Survey.Crew;
    public IReadOnlyList<Site> Sites => Survey.Sites;
    public ReadOnlyObservableCollection<Mission> Missions { get; }
    public ReadOnlyObservableCollection<Signal> Signals { get; }
    public ReadOnlyObservableCollection<LogEntry> Log { get; }
    public int ActiveCount => _missions.Count(item => !item.IsComplete);
    public int UnreadCount => _signals.Count(item => item.IsUnread);
    public IEnumerable<Signal> RecentSignals => _signals.Take(3);
    public bool IsFinished => ActiveCount == 0;
    public bool HasUnread => UnreadCount > 0;
    public IEnumerable<Mission> Next => _missions.Where(item => !item.IsComplete).Take(3);

    public Mission GetMission(int id) => _missions.First(item => item.Id == id);

    public Mission[] Search(string? query, MissionFilter filter)
    {
        var term = query?.Trim();
        return _missions.Where(item => filter switch
            {
                MissionFilter.Completed => item.IsComplete,
                MissionFilter.Active => !item.IsComplete,
                _ => true
            })
            .Where(item => string.IsNullOrEmpty(term) ||
                           item.Plan.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                           item.Plan.Owner.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                           item.Plan.Site.Title.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    public Mission Plan(MissionPlan plan)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plan.Title);
        var mission = new Mission(++_lastId, plan with { Title = plan.Title.Trim() });
        _missions.Insert(0, mission);
        Record(mission, Planned);
        return mission;
    }

    public Mission FileReport(Mission mission, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        var current = GetMission(mission.Id);
        if (!ReferenceEquals(current, mission) || current.IsComplete)
        {
            return current;
        }

        var filed = current with { Report = text.Trim() };
        _missions[_missions.IndexOf(current)] = filed;
        Record(filed, Filed);
        return filed;
    }

    public bool UndoReport(Mission filed)
    {
        if (!filed.IsComplete || !ReferenceEquals(GetMission(filed.Id), filed))
        {
            return false;
        }

        var reopened = filed with { Report = null };
        _missions[_missions.IndexOf(filed)] = reopened;
        Record(reopened, Reopened);
        return true;
    }

    public void MarkRead(Signal signal)
    {
        var index = _signals.IndexOf(signal);
        if (index >= 0 && signal.IsUnread)
        {
            _signals[index] = signal with { IsUnread = false };
            Notify(nameof(UnreadCount));
            Notify(nameof(RecentSignals));
            Notify(nameof(HasUnread));
        }
    }

    private void Record(Mission mission, string action)
    {
        _log.Insert(0, new LogEntry(mission.Id, action, mission.Plan));
        Notify(nameof(Next));
        Notify(nameof(IsFinished));
        Notify(nameof(ActiveCount));
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
