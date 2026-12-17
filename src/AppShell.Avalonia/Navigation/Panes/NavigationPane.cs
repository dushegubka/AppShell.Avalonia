namespace AppShell.Avalonia.Navigation.Panes;

using System.ComponentModel;
using System.Windows.Input;

public sealed class NavigationPane : INotifyPropertyChanged
{
    private const string RequiredPrimary = "The primary pane must remain available.";
    private readonly PaneGroup _group;
    private readonly PaneCommand _select;
    private bool _available = true;
    private bool _detached;

    internal NavigationPane(PaneGroup group, double minSharedWidth)
    {
        _group = group;
        MinSharedWidth = minSharedWidth;
        _select = new PaneCommand(this);
    }

    public double MinSharedWidth { get; private set; }
    public bool IsVisible => IsSelected || IsShared;
    public bool IsSelected { get; private set; }
    public bool IsShared { get; private set; }
    public ICommand SelectCommand => _select;
    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsAvailable
    {
        get => _available;
        set
        {
            if (_detached || _available == value)
            {
                return;
            }

            if (this == _group.Primary)
            {
                throw new InvalidOperationException(RequiredPrimary);
            }

            _available = value;
            _group.Update();
            _select.Refresh();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsAvailable)));
        }
    }

    public void Select() => _group.Select(this);

    internal void SetThreshold(double width)
    {
        MinSharedWidth = width;
        _group.Update();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MinSharedWidth)));
    }

    internal void Detach()
    {
        _detached = true;
        _available = false;
        SetState(false, false);
        _select.Refresh();
    }

    internal void SetState(bool selected, bool shared)
    {
        if (IsSelected == selected && IsShared == shared)
        {
            return;
        }

        IsSelected = selected;
        IsShared = shared;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }
}
