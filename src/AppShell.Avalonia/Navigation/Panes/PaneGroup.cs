namespace AppShell.Avalonia.Navigation.Panes;

using System.Windows.Input;

/// <summary>Coordinates a primary pane and independent companions without reparenting their controls.
/// Bind BackCommand to AppShell.BackHandler on the owning page. In XAML, <see cref="Pane"/>
/// manages the group and measures the parent panel. For manual groups call Resize with the available width.</summary>
public sealed class PaneGroup
{
    private readonly List<NavigationPane> _companions = [];
    internal PaneBackCommand Back { get; }
    private double _width;
    private NavigationPane _selected;

    public PaneGroup()
    {
        Primary = new NavigationPane(this, double.PositiveInfinity);
        _selected = Primary;
        Back = new PaneBackCommand(this);
        Update();
    }

    public NavigationPane Primary { get; private set; }

    /// <summary>Returns from the innermost active pane before leaving the enclosing group.</summary>
    public ICommand BackCommand => Back;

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

    internal NavigationPane AttachPrimary()
    {
        if (!Primary.IsAvailable)
        {
            Primary = new NavigationPane(this, double.PositiveInfinity);
            Update();
        }

        return Primary;
    }

    internal void Remove(NavigationPane pane)
    {
        if (pane == Primary || _companions.Remove(pane))
        {
            pane.Detach();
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
            _selected = Primary.IsAvailable ? Primary : _companions.FirstOrDefault(item => item.IsAvailable) ?? Primary;
        }

        var sharing = false;
        foreach (var pane in _companions)
        {
            var shared = pane.IsAvailable && pane.MinSharedWidth <= _width;
            sharing |= shared;
            pane.SetState(_selected == pane && !shared, shared);
        }

        var primary = Primary.IsAvailable && (_selected == Primary || _selected.MinSharedWidth <= _width);
        Primary.SetState(primary, primary && sharing);
        Back.Refresh();
    }

    private static void ValidateWidth(double width)
    {
        if (!double.IsFinite(width) || width < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }
    }
}
