namespace AppShell.Avalonia.Navigation.Panes;

using System.Windows.Input;

/// <summary>Coordinates a primary pane and independent companions without reparenting their controls.
/// Bind BackCommand to AppShell.BackHandler on the owning page. In XAML, <see cref="Pane"/>
/// manages the group and measures the parent panel. For manual groups call Resize with the available width.</summary>
/// <remarks>Only the owner can change a declarative group's membership, width or pane availability.
/// Back visits visible nested groups in order of most recent selection. It skips groups without a return target.</remarks>
public sealed class PaneGroup : IPaneGroupState
{
    private readonly List<NavigationPane> _companions = [];
    private const string ManagedGroup = "Use the Pane attached properties to configure a group owned by a panel.";
    private bool _updating;
    private bool _invalidated;
    private double _width;
    private NavigationPane _selected;

    public PaneGroup() : this(null)
    {
    }

    internal PaneGroup(PaneHost? host)
    {
        Host = host;
        Primary = new NavigationPane(this, double.PositiveInfinity);
        _selected = Primary;
        Back = new PaneBackCommand(this);
        Update();
    }

    internal PaneHost? Host { get; }
    internal PaneBackCommand Back { get; }

    public NavigationPane Primary { get; private set; }
    IPaneState IPaneGroupState.Primary => Primary;

    /// <summary>Returns from the innermost active pane before leaving the enclosing group.</summary>
    public ICommand BackCommand => Back;

    /// <summary>Below this width the companion replaces the primary when selected.
    /// At and above it the companion stays visible alongside the active content.</summary>
    public NavigationPane Add(double minSharedWidth)
    {
        VerifyManual();
        return AddPane(minSharedWidth);
    }

    internal NavigationPane AddPane(double minSharedWidth)
    {
        ValidateWidth(minSharedWidth);
        var pane = new NavigationPane(this, minSharedWidth);
        _companions.Add(pane);
        Update();
        return pane;
    }

    public void Resize(double width)
    {
        VerifyManual();
        SetWidth(width);
    }

    internal void SetWidth(double width)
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

    internal NavigationPane? FindChild(global::Avalonia.Controls.Control child)
    {
        if (Primary.Element == child)
        {
            return Primary;
        }

        foreach (var pane in _companions)
        {
            if (pane.Element == child)
            {
                return pane;
            }
        }

        return null;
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
        if (!pane.CanSelect)
        {
            return;
        }

        Host?.Activate();
        if (_selected != pane)
        {
            _selected = pane;
            Update();
        }
    }

    internal void VerifyManual()
    {
        if (Host is not null)
        {
            throw new InvalidOperationException(ManagedGroup);
        }
    }

    internal void Update()
    {
        if (_updating)
        {
            _invalidated = true;
            return;
        }

        _updating = true;
        try
        {
            do
            {
                _invalidated = false;
                Reconcile();
            } while (_invalidated);
        }
        finally
        {
            _updating = false;
        }
    }

    private void Reconcile()
    {
        if (!_selected.CanSelect)
        {
            _selected = Primary.CanSelect ? Primary : _companions.FirstOrDefault(item => item.CanSelect) ?? Primary;
        }

        // Commit every flag before calling application code. A nested change requests another pass.
        var sharing = false;
        var changed = false;
        foreach (var pane in _companions)
        {
            var shared = pane.IsAvailable && pane.MinSharedWidth <= _width;
            sharing |= shared;
            changed |= pane.SetState(_selected == pane, shared);
        }

        var primary = Primary.IsAvailable && (_selected == Primary || _selected.MinSharedWidth <= _width);
        changed |= Primary.SetState(primary && _selected == Primary, primary && sharing);
        if (changed)
        {
            Primary.Publish();
            for (var index = 0; index < _companions.Count && !_invalidated; index++)
            {
                _companions[index].Publish();
            }
        }

        if (!_invalidated)
        {
            Back.Refresh();
        }
    }

    private static void ValidateWidth(double width)
    {
        if (!double.IsFinite(width) || width < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }
    }
}
