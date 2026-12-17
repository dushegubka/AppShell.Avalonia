namespace AppShell.Avalonia.Navigation.Panes;

using System.ComponentModel;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;

public sealed class NavigationPane : INotifyPropertyChanged
{
    private const string RequiredPrimary = "The primary pane must remain available.";
    private readonly PaneGroup _group;
    private readonly PaneCommand _select;
    private bool _available = true;
    private bool _detached;
    private bool _changed;

    internal Control? Element { get; set; }

    internal bool CanSelect => IsAvailable && (Element is null ||
                                               Element.GetBaseValue(Visual.IsVisibleProperty).GetValueOrDefault(true));

    internal NavigationPane(PaneGroup group, double minSharedWidth)
    {
        _group = group;
        MinSharedWidth = minSharedWidth;
        _select = new PaneCommand(this);
    }

    public double MinSharedWidth { get; private set; }
    public bool IsVisible => IsSelected || IsShared;

    /// <summary>The selected pane, including the one to retain when shared panes collapse.</summary>
    public bool IsSelected { get; private set; }

    public bool IsShared { get; private set; }
    public ICommand SelectCommand => _select;
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>For a declarative pane change Pane.IsAvailable on its control instead.</summary>
    public bool IsAvailable
    {
        get => _available;
        set
        {
            _group.VerifyManual();
            SetAvailable(value);
        }
    }

    internal void SetAvailable(bool value)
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

    /// <summary>Selects this pane unless unavailable or explicitly hidden by the application.
    /// A shared pane stays selected when the layout narrows.</summary>
    public void Select() => _group.Select(this);

    internal void SetThreshold(double width)
    {
        MinSharedWidth = width;
        _group.Update();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MinSharedWidth)));
    }

    internal void Detach()
    {
        Element = null;
        _detached = true;
        _available = false;
        SetState(false, false);
        Publish();
        _select.Refresh();
    }

    internal bool SetState(bool selected, bool shared)
    {
        if (IsSelected == selected && IsShared == shared)
        {
            return _changed;
        }

        IsSelected = selected;
        IsShared = shared;
        _changed = true;
        return true;
    }

    internal void Publish()
    {
        if (_changed)
        {
            _changed = false;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        }
    }
}
