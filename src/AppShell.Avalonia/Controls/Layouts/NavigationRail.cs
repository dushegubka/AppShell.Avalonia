namespace AppShell.Avalonia.Controls.Layouts;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;

/// <summary>Connects a side rail to the template's native split pane. Its content stays attached.</summary>
internal sealed class NavigationRail : IDisposable
{
    internal const string TogglePart = "PART_RailToggle";
    internal const string BackdropPart = "PART_RailBackdrop";
    private readonly AppShell _shell;
    private readonly SplitView _split;
    private readonly Button? _toggle;
    private readonly Button? _backdrop;
    private readonly bool _useWithoutExpansion;
    private bool _overlay;

    internal NavigationRail(AppShell shell, SplitView split, INameScope scope, bool useWithoutExpansion)
    {
        _shell = shell;
        _split = split;
        _useWithoutExpansion = useWithoutExpansion;
        _toggle = scope.Find(TogglePart) as Button;
        _backdrop = scope.Find(BackdropPart) as Button;
        if (_toggle is not null)
        {
            _toggle.Click += Toggle;
        }

        if (_backdrop is not null)
        {
            _backdrop.Click += Toggle;
        }

        _split.PropertyChanged += OnSplitChanged;
    }

    internal bool IsActive => _shell.IsSideRail && _shell.IsNavigationEffectivelyVisible &&
                              (_useWithoutExpansion || _shell.CurrentLayout?.ShowExpandButton == true ||
                               _shell.IsSet(AppShell.IsRailExpandedProperty) ||
                               _shell.IsRailExpanded ||
                               !double.IsNaN(_shell.CurrentLayout?.ExpandedWidth ?? double.NaN));

    internal bool HasPane => _split.Pane is not null;
    internal bool IsOverlayOpen => HasPane && _split.IsPaneOpen && _overlay;

    internal void SetPane(Border? pane)
    {
        var hidingOverlay = IsOverlayOpen && !_shell.IsNavigationEffectivelyVisible;
        _split.Classes.Remove("expandable-rail");
        _split.Classes.Remove("local-overlay");
        if (HasPane)
        {
            _shell.ResourcesChanged -= OnResourcesChanged;
        }

        _split.Pane = pane;
        if (pane is not null)
        {
            _shell.ResourcesChanged += OnResourcesChanged;
        }
        else
        {
            _split.IsPaneOpen = false;
            _split.DisplayMode = SplitViewDisplayMode.Inline;
            if (hidingOverlay)
            {
                Collapse();
            }
        }
    }

    internal void Apply()
    {
        var layout = _shell.CurrentLayout;
        if (_toggle is not null)
        {
            _toggle.IsVisible = HasPane && layout?.ShowExpandButton == true;
        }

        _overlay = layout?.ExpansionMode is SplitViewDisplayMode.Overlay or SplitViewDisplayMode.CompactOverlay;
        if (_backdrop is not null)
        {
            _backdrop.IsVisible = HasPane && _overlay && _shell.IsRailExpanded;
        }

        if (!HasPane)
        {
            return;
        }

        var right = _shell.TabStripPlacement == Dock.Right;
        var expanded = _shell.IsRailExpanded;
        _split.PanePlacement = right ? SplitViewPanePlacement.Right : SplitViewPanePlacement.Left;
        // CompactOverlay handles Back on the whole TopLevel. Keep the same reservation in the
        // template when the application owns system Back, without installing that listener.
        UpdateBackHandling();
        UpdateWidths();
        _split.IsPaneOpen = expanded;
        _split.Classes.Set("expandable-rail", true);
        _toggle?.Classes.Set("expanded", expanded);
        _toggle?.Classes.Set("points-left", expanded != right);
    }

    internal void UpdateBackHandling()
    {
        if (!HasPane)
        {
            return;
        }

        _split.Classes.Set("local-overlay", _overlay && !_shell.HandleSystemBack);
        _split.DisplayMode = _overlay && _shell.HandleSystemBack
            ? SplitViewDisplayMode.CompactOverlay
            : SplitViewDisplayMode.CompactInline;
    }

    private void OnResourcesChanged(object? sender, ResourcesChangedEventArgs args) => UpdateWidths();

    private void UpdateWidths()
    {
        if (_split.Pane is not Border surface)
        {
            return;
        }

        var layout = _shell.CurrentLayout;
        var outside = surface.Margin.Left + surface.Margin.Right;
        var compact = Length(layout?.Width, "AppShell.Size.RailWidth", "AppShell.RailWidth", 96);
        var open = Length(layout?.ExpandedWidth, "AppShell.Size.SidebarWidth", "AppShell.SidebarWidth", 232);
        _split.CompactPaneLength = compact + outside;
        _split.OpenPaneLength = Math.Max(compact, open) + outside;
    }

    private double Length(double? value, string key, string legacyKey, double fallback) =>
        value is { } specified && !double.IsNaN(specified)
            ? specified
            : _shell.FindResource(key) as double? ?? _shell.FindResource(legacyKey) as double? ?? fallback;

    private void Toggle(object? sender, RoutedEventArgs args) =>
        _shell.SetCurrentValue(AppShell.IsRailExpandedProperty,
            ReferenceEquals(sender, _toggle) && !_shell.IsRailExpanded);

    internal void Collapse() => _shell.SetCurrentValue(AppShell.IsRailExpandedProperty, false);

    private void OnSplitChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == SplitView.IsPaneOpenProperty && HasPane && _shell.IsRailExpanded != _split.IsPaneOpen)
        {
            _shell.SetCurrentValue(AppShell.IsRailExpandedProperty, _split.IsPaneOpen);
        }
    }

    public void Dispose()
    {
        _shell.ResourcesChanged -= OnResourcesChanged;
        _split.PropertyChanged -= OnSplitChanged;
        if (_backdrop is not null)
        {
            _backdrop.Click -= Toggle;
        }

        if (_toggle is not null)
        {
            _toggle.Click -= Toggle;
        }
    }
}
