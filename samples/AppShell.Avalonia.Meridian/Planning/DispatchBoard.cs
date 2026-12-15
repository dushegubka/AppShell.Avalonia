namespace AppShell.Avalonia.Meridian.Planning;

using System.Collections.ObjectModel;
using System.ComponentModel;
using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class DispatchBoard : INotifyPropertyChanged
{
    private const string Operator = "Диспетчер";
    private readonly ObservableCollection<Message> _messages = [];
    private const int HistoryLimit = 120;
    private readonly ObservableCollection<Entry> _history = [];
    private Proposal? _latest;

    public DispatchBoard()
    {
        History = new ReadOnlyObservableCollection<Entry>(_history);
        Messages = new ReadOnlyObservableCollection<Message>(_messages);
        _messages.Add(new Message(TrafficSeed.FeaturedId, Snapshot.Get(TrafficSeed.FeaturedId).Code,
            "Координатор перрона", "Запрос на перенос с A02 на B03. Проверьте занятые интервалы."));
        var atGate = Snapshot.Range(Gate.B03, TrafficSeed.OpeningMinute, TrafficSeed.OpeningMinute + 1).Single();
        _messages.Add(new Message(atGate.Id, atGate.Code, "Служба багажа", "Загрузка завершается по плану."));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ReadOnlyObservableCollection<Entry> History { get; }
    public ReadOnlyObservableCollection<Message> Messages { get; }

    public void Send(int id, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (_messages.Count >= HistoryLimit)
        {
            _messages.RemoveAt(_messages.Count - 1);
        }

        _messages.Insert(0, new Message(id, Snapshot.Get(id).Code, Operator, text.Trim()));
        Notify(nameof(Messages));
    }

    public Schedule Snapshot { get; private set; } = new(TrafficSeed.Create());
    public bool Connected { get; private set; } = true;
    public bool CanUndo => Connected && _latest is not null;
    public Entry? Last => _history.FirstOrDefault();

    public void ToggleLink()
    {
        Connected = !Connected;
        Notify(nameof(Connected));
        Notify(nameof(CanUndo));
    }

    public Decision Apply(Proposal proposal) => Update(proposal, false);
    public Decision Undo(Proposal proposal) => Update(proposal, true);
    public Decision UndoLatest() => _latest is null ? Decision.Unavailable : Undo(_latest);

    private Decision Update(Proposal proposal, bool undo)
    {
        if (!Connected)
        {
            return Decision.Offline;
        }

        if (!proposal.CanApply)
        {
            return Decision.Unavailable;
        }

        if (undo ? !ReferenceEquals(proposal, _latest) : !ReferenceEquals(proposal.Source, Snapshot))
        {
            return Decision.Stale;
        }

        // Publish the full assignment at once, including on undo. Never reuse an earlier revision identity.
        var next = Snapshot.Flights.ToArray();
        foreach (var change in proposal.Changes)
        {
            next[change.Before.Id] = undo ? change.Before : change.After;
        }

        Snapshot = new Schedule(next);
        _latest = undo ? null : proposal;
        if (_history.Count >= HistoryLimit)
        {
            _history.RemoveAt(_history.Count - 1);
        }

        _history.Insert(0, new Entry(next[proposal.Changes[0].Before.Id], proposal.Count, undo));
        Notify(nameof(Snapshot));
        Notify(nameof(Last));
        Notify(nameof(CanUndo));
        return Decision.Accepted;
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
