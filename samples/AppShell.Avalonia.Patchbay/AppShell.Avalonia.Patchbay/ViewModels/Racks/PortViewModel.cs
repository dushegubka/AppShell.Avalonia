namespace AppShell.Avalonia.Patchbay.ViewModels.Racks;

using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.ViewModels.Planning;

public sealed partial class PortViewModel : ViewModelBase
{
    private const string TipFormat = "{0}  /  {1}";
    private readonly RackPaneViewModel _owner;

    public PortViewModel(RackPaneViewModel owner, PortId id)
    {
        _owner = owner;
        Id = id;
        Info = owner.Desk.Board.Describe(id);
        Update(owner.Desk.Board);
    }

    public PortId Id { get; }
    public PortInfo Info { get; private set; }
    public bool Chosen { get; private set; }
    public bool Highlighted { get; private set; }
    public bool Reserved { get; private set; }
    public bool Lit => Info.Connected || Reserved;
    public string Tip => string.Format(TipFormat, Id, Info.Title);
    public string Number => Id.Number.ToString("00");
    public Jacket Color { get; private set; }

    internal void Update(BoardViewModel board)
    {
        var info = board.Describe(Id);
        var draft = board.Previewing ? null : board.Drafts.FirstOrDefault(item => item.Holds(Id));
        var selected = board.Selected == Id;
        var highlight = board.Info.Peer == Id;
        var color = draft?.Jacket ?? info.Line?.Jacket ?? Jacket.Mint;
        if (info.Line == Info.Line && info.IsPlanned == Info.IsPlanned && Chosen == selected &&
            Highlighted == highlight && Reserved == (draft is not null) && Color == color)
        {
            return;
        }

        Info = info;
        Chosen = selected;
        Highlighted = highlight;
        Reserved = draft is not null;
        Color = color;
        OnPropertyChanged(string.Empty);
    }

    [RelayCommand]
    private Task PickAsync(CancellationToken token) => _owner.Desk.PickAsync(_owner, Id, token);

    [RelayCommand]
    private Task InspectAsync(CancellationToken token) => _owner.OpenPortAsync(this, token);

    [RelayCommand]
    private Task TraceAsync(CancellationToken token) => _owner.Desk.TraceAsync(Id, token);
}
