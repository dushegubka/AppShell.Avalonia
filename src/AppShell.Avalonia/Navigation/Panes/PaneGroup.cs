namespace AppShell.Avalonia.Navigation.Panes;

using System.Windows.Input;

/// <summary>Coordinates a primary pane and independent companions without reparenting their controls.
/// Bind BackCommand to AppShell.BackHandler on the owning page. Call Resize with the available width.</summary>
public sealed class PaneGroup
{
    private readonly List<NavigationPane> _companions = [];
    private readonly PaneCommand _back;
    private double _width;
    private NavigationPane _selected;

    public PaneGroup()
    {
        Primary = new NavigationPane(this, double.PositiveInfinity);
        _selected = Primary;
        _back = new PaneCommand(Primary, true);
        Update();
    }

    public NavigationPane Primary { get; }
    public ICommand BackCommand => _back;

    /// <summary>Below this width the companion replaces the primary when selected.
    /// At and above it the companion stays visible alongside the active content.</summary>
    public NavigationPane Add(double minSharedWidth)
    {
        ValidateWidth(minSharedWidth);
        var pane = new NavigationPane(this, minSharedWidth);
        _companions.Add(pane);
        Update();
        return pane;
    }

    public void Resize(double width)
    {
        ValidateWidth(width);
        if (!_width.Equals(width))
        {
            _width = width;
            Update();
        }
    }

    internal void Select(NavigationPane pane)
    {
        if (pane.IsAvailable && _selected != pane)
        {
            _selected = pane;
            Update();
        }
    }

    internal void Update()
    {
        if (!_selected.IsAvailable)
        {
            _selected = Primary;
        }

        var sharing = false;
        foreach (var pane in _companions)
        {
            var shared = pane.IsAvailable && pane.MinSharedWidth <= _width;
            sharing |= shared;
            pane.SetState(_selected == pane && !shared, shared);
        }

        var primary = _selected == Primary || _selected.MinSharedWidth <= _width;
        Primary.SetState(primary, primary && sharing);
        _back.Refresh();
    }

    private static void ValidateWidth(double width)
    {
        if (!double.IsFinite(width) || width < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }
    }
}
