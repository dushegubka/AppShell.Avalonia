namespace AppShell.Avalonia.Controls.Layouts;

using global::Avalonia;
using System.Diagnostics;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Data;
using global::Avalonia.Threading;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using Drawers;
using Overflow;
using Sections;

/// <summary>Moves only the existing section menu between a dock and a native drawer.</summary>
internal sealed class NavigationMenuHost : IDisposable
{
    internal const string DockPart = "PART_NavigationDock";
    internal const string SurfacePart = "PART_NavigationSurface";
    internal const string ScrollPart = "PART_NavigationScroll";
    internal const string DrawerPart = "PART_NavigationDrawer";
    internal const string TogglePart = "PART_NavigationToggle";
    internal const string RailPart = "PART_NavigationRail";

    private const string MissingSurface =
        "Built-in navigation menu requires a Border named PART_NavigationSurface and a ScrollViewer named PART_NavigationScroll.";

    private const string MissingDock = "Docked navigation menu requires a Decorator named PART_NavigationDock.";

    private const string MissingDrawer =
        "Drawer navigation requires a DrawerPage named PART_NavigationDrawer and a Button named PART_NavigationToggle.";

    private const string MissingRail = "Expandable navigation rail requires a SplitView named PART_NavigationRail.";
    private const double DefaultDrawerLength = 320;
    private readonly INavigationMenu _shell;
    private AppShell? _owner;
    private bool _tracking;
    private readonly Decorator? _dock;
    private readonly Border _surface;
    private readonly ScrollViewer _scroll;
    private readonly DrawerPage? _drawer;
    private readonly DrawerInput? _drawerInput;
    private readonly Button? _toggle;
    private readonly object? _flatMenu;
    private IDataTemplate? _menuTemplate;
    private SectionMenu? _groups;
    private readonly NavigationRail? _rail;
    private List<IDisposable>? _overrides;
    private bool _applying;
    private bool _applyAgain;
    private (NavigationLayout? Layout, bool Vertical, bool Drawer, bool Floating, bool Rail) _applied;

    private NavigationMenuHost(INavigationMenu shell, Decorator? dock, Border surface, ScrollViewer scroll,
        DrawerPage? drawer, Button? toggle, NavigationRail? rail)
    {
        _shell = shell;
        _dock = dock;
        _surface = surface;
        _scroll = scroll;
        _flatMenu = scroll.Content;
        _drawer = drawer;
        _toggle = toggle;
        _rail = rail;
        if (toggle is not null && drawer is not null)
        {
            toggle.Click += Toggle;
            drawer.PropertyChanged += OnDrawerChanged;
            _drawerInput = new DrawerInput();
            _drawerInput.Attach(drawer);
        }

        _shell.Control.KeyDown += OnKeyDown;
        _surface.PropertyChanged += OnSurfaceChanged;
    }

    internal static NavigationMenuHost? Connect(INavigationMenu shell, INameScope scope)
    {
        var dockPart = scope.Find(DockPart);
        var surfacePart = scope.Find(SurfacePart);
        var scrollPart = scope.Find(ScrollPart);
        var drawerPart = scope.Find(DrawerPart);
        var togglePart = scope.Find(TogglePart);
        var railPart = scope.Find(RailPart);
        if (surfacePart is not Border surface || scrollPart is not ScrollViewer scroll)
        {
            if (dockPart is not null || surfacePart is not null || scrollPart is not null || drawerPart is not null ||
                togglePart is not null || railPart is not null)
            {
                Debug.WriteLine(MissingSurface);
            }

            return null;
        }

        var dock = dockPart as Decorator;
        var drawer = drawerPart as DrawerPage;
        var toggle = togglePart as Button;
        var rail = shell.Control is AppShell owner && railPart is SplitView split
            ? new NavigationRail(owner, split, scope, dock is null)
            : null;
        if (dock is null)
        {
            Debug.WriteLine(MissingDock);
        }

        if (drawer is null || toggle is null)
        {
            Debug.WriteLine(MissingDrawer);
            drawer = null;
            if (toggle is not null)
            {
                toggle.IsVisible = false;
                toggle = null;
            }
        }

        if (shell.Control is AppShell && rail is null)
        {
            Debug.WriteLine(MissingRail);
        }

        if (dock is null && drawer is null && rail is null)
        {
            return null;
        }

        return new NavigationMenuHost(shell, dock, surface, scroll, drawer, toggle, rail);
    }

    private void OnSurfaceChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == StyledElement.ThemeProperty && _shell.CurrentLayout?.Theme is null)
        {
            _applied = default;
            Apply();
        }
    }

    internal void Apply()
    {
        // Restoring template values can synchronously trigger another layout through a binding.
        if (_applying)
        {
            _applyAgain = true;
            return;
        }

        _applying = true;
        try
        {
            do
            {
                _applyAgain = false;
                ApplyCore();
            } while (_applyAgain);
        }
        finally
        {
            _applying = false;
        }
    }

    private void ApplyCore()
    {
        var focused = MenuFocus();
        var layout = _shell.CurrentLayout;
        var edge = _shell.Control.TabStripPlacement;
        var vertical = edge is Dock.Left or Dock.Right;
        var drawer = _shell.NavigationMenu == NavigationMenu.Drawer ? _drawer : null;
        var floating = _shell.IsNavigationFloating;

        var rail = drawer is null && _rail?.IsActive == true;
        var dock = drawer is null && !rail ? _dock : null;
        if ((drawer is not null) != ReferenceEquals(_drawer?.Drawer, _surface) ||
            rail != (_rail?.HasPane == true) || (dock is not null) != ReferenceEquals(_dock?.Child, _surface))
        {
            if (_drawer?.IsOpen == true)
            {
                Dismiss();
            }

            if (_dock is not null)
            {
                _dock.Child = null;
            }

            if (_drawer is not null)
            {
                _drawer.Drawer = null;
            }

            _rail?.SetPane(rail ? _surface : null);
            if (drawer is not null)
            {
                drawer.Drawer = _surface;
            }
            else if (dock is not null)
            {
                dock.Child = _surface;
            }
        }

        if (_toggle is not null)
        {
            _toggle.IsVisible = drawer is not null && _shell.IsNavigationEffectivelyVisible;
        }

        if (_dock is not null)
        {
            _dock.IsVisible = dock is not null && _shell.IsNavigationEffectivelyVisible;
        }

        if (!_shell.IsNavigationEffectivelyVisible)
        {
            Dismiss();
        }

        ApplyGeometry(layout, vertical, drawer is not null, floating);
        _surface.Classes.Set("default-surface", _surface.Theme is null);
        _surface.Classes.Set("floating", floating);
        _surface.Classes.Set("sidebar", _shell.NavigationMenu == NavigationMenu.Sidebar && vertical && !rail);
        _surface.Classes.Set("rail", _shell.NavigationMenu == NavigationMenu.Rail && vertical && !rail);
        _scroll.VerticalScrollBarVisibility =
            vertical || drawer is not null ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        if (_shell.Control.ItemsPanelRoot is NavigationOverflowPanel panel)
        {
            panel.ApplyLayout(_shell);
        }

        RefreshMenu(focused);
        _rail?.Apply();
        Track(IsOpen);
        if (drawer is not null && _toggle is not null)
        {
            _toggle.HorizontalAlignment = edge == Dock.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            DockPanel.SetDock(_toggle, edge == Dock.Bottom ? Dock.Bottom : Dock.Top);
            drawer.DrawerPlacement = edge switch
            {
                Dock.Top => DrawerPlacement.Top,
                Dock.Bottom => DrawerPlacement.Bottom,
                Dock.Right => DrawerPlacement.Right,
                _ => DrawerPlacement.Left
            };
            UpdateDrawerLength();
        }
    }

    internal void UpdateRailBackHandling() => _rail?.UpdateBackHandling();

    internal bool UsesGroups => _groups is not null;
    internal bool UsesCustomMenu => _menuTemplate is not null;
    internal bool GroupOpen => _groups?.IsOpen == true;
    internal bool BackInGroup() => _groups?.Back() == true;

    internal void SelectionChanged()
    {
        _groups?.Close();
        if (_groups is not null && _scroll.Content is NavigationOverflowPanel panel)
        {
            panel.RefreshGroupSelection();
        }
    }

    private (bool Within, NavigationNode? Node) MenuFocus()
    {
        if (!_scroll.IsKeyboardFocusWithin)
        {
            return default;
        }

        var button = TopLevel.GetTopLevel(_scroll)?.FocusManager.GetFocusedElement() as Button;
        return (true, button?.DataContext as NavigationNode);
    }

    internal void RefreshGroups() => RefreshMenu(MenuFocus());

    private void RefreshMenu((bool Within, NavigationNode? Node) focused)
    {
        if (_shell.CurrentLayout?.MenuTemplate is { } template)
        {
            if (!ReferenceEquals(_menuTemplate, template))
            {
                ShowCustomMenu(template);
                RestoreFocus(focused);
            }

            return;
        }

        var wasCustom = _menuTemplate is not null;
        if (wasCustom)
        {
            ReleaseCustomMenu();
        }

        if (_shell.Control is not AppShell shell)
        {
            if (wasCustom)
            {
                _scroll.Content = _flatMenu;
            }

            return;
        }

        _groups?.Close();
        var mode = shell.CurrentLayout?.GroupDisplay ?? GroupDisplay.Auto;
        if (!shell.HasGroups || mode == GroupDisplay.Flat)
        {
            if (wasCustom || _groups is not null)
            {
                _groups = null;
                _scroll.Content = _flatMenu;
                shell.Tabs.RefreshRealizedTabs();
                RestoreFocus(focused);
            }

            return;
        }

        if (mode == GroupDisplay.Auto)
        {
            mode = shell.PresentedMenu switch
            {
                NavigationMenu.Drawer or NavigationMenu.Sidebar => GroupDisplay.Inline,
                NavigationMenu.Bar => GroupDisplay.DrillDown,
                null when shell.TabStripPlacement is Dock.Left or Dock.Right => GroupDisplay.Inline,
                _ => GroupDisplay.Flyout
            };
        }

        var wasFlat = !wasCustom && _groups is null;
        _groups = new SectionMenu(shell, mode);
        if (wasFlat)
        {
            shell.Tabs.RefreshRealizedTabs();
        }

        _scroll.Content = _groups.Build();
        RestoreFocus(focused);
    }

    private void ShowCustomMenu(IDataTemplate template)
    {
        // Build directly: using the shell as a ContentControl's Content would reparent it.
        var content = template.Build(_shell.Control);
        var wasFlat = _menuTemplate is null && _groups is null;
        ReleaseCustomMenu();
        _groups?.Close();
        _groups = null;
        _menuTemplate = template;
        if (wasFlat && _shell.Control is AppShell owner)
        {
            owner.Tabs.RefreshRealizedTabs();
        }

        content?.SetCurrentValue(StyledElement.DataContextProperty, _shell.Control);
        _scroll.Content = content;
    }

    private void ReleaseCustomMenu()
    {
        if (_menuTemplate is not null && _scroll.Content is Control content)
        {
            // Release bound icons and badges before the next menu attaches the same visuals.
            content.ClearValue(StyledElement.DataContextProperty);
        }

        _menuTemplate = null;
    }

    private void RestoreFocus((bool Within, NavigationNode? Node) focused)
    {
        if (!focused.Within)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (!_scroll.IsAttachedToVisualTree() ||
                TopLevel.GetTopLevel(_scroll)?.FocusManager.GetFocusedElement() is not null)
            {
                return;
            }

            if (_toggle is { IsVisible: true } && _drawer is { IsOpen: false })
            {
                _toggle.Focus(NavigationMethod.Tab);
                return;
            }

            SelectionTarget(focused.Node)?.Focus(NavigationMethod.Tab);
        }, DispatcherPriority.Loaded);
    }

    private void ApplyGeometry(NavigationLayout? layout, bool vertical, bool drawer, bool floating)
    {
        // The animated SplitView slot owns the rail width, including with a fixed-width surface theme.
        var rail = _rail?.HasPane == true;
        var next = (layout, vertical, drawer, floating, rail);
        if (_applied == next)
        {
            return;
        }

        _applied = next;
        ClearOverrides();
        if (layout?.Theme is { } theme)
        {
            Override(StyledElement.ThemeProperty, theme);
        }

        var width = drawer && vertical || double.IsNaN(layout?.Width ?? double.NaN) ? null : layout?.Width;
        SetOptional(Layoutable.WidthProperty, rail ? double.NaN : width);
        SetOptional(Layoutable.HeightProperty, drawer && !vertical || double.IsNaN(layout?.Height ?? double.NaN)
            ? null
            : layout?.Height);
        SetOptional(Layoutable.MarginProperty, layout?.Margin);
        SetOptional(Decorator.PaddingProperty, layout?.Padding);
        SetOptional(Border.CornerRadiusProperty, layout?.CornerRadius);
        var center = floating && !drawer && _surface.Theme is null;
        SetOptional(Layoutable.HorizontalAlignmentProperty,
            rail
                ? HorizontalAlignment.Stretch
                : layout?.HorizontalAlignment ?? (center && !vertical ? HorizontalAlignment.Center : null));
        SetOptional(Layoutable.VerticalAlignmentProperty,
            layout?.VerticalAlignment ?? (center && vertical ? VerticalAlignment.Center : null));
    }

    private void SetOptional<T>(StyledProperty<T> property, T? value) where T : struct
    {
        if (value is { } assigned)
        {
            Override(property, assigned);
        }
    }

    private void Override<T>(StyledProperty<T> property, T value)
    {
        // Preserve the template's bindings and expose their latest values when the rule ends.
        (_overrides ??= []).Add(_surface.SetValue(property, value, BindingPriority.Animation)!);
    }

    private void ClearOverrides()
    {
        if (_overrides is null)
        {
            return;
        }

        foreach (var item in _overrides)
        {
            item.Dispose();
        }

        _overrides.Clear();
    }

    internal void UpdateDrawerLength()
    {
        if (_drawer is null)
        {
            return;
        }

        var vertical = _shell.Control.TabStripPlacement is Dock.Left or Dock.Right;
        var limit = vertical ? _shell.Control.Bounds.Width : _shell.Control.Bounds.Height;
        // In an auto-sized header the closed control is only as tall as its toggle.
        if (_shell.Control is ShellNavigationView view && double.IsNaN(vertical ? view.Width : view.Height) &&
            TopLevel.GetTopLevel(view) is { } window)
        {
            limit = vertical ? window.ClientSize.Width : window.ClientSize.Height;
        }

        var requested = (vertical ? _shell.CurrentLayout?.Width : _shell.CurrentLayout?.Height) ?? double.NaN;
        if (limit > 0)
        {
            var length = Math.Min(limit, double.IsNaN(requested) ? DefaultDrawerLength : requested);
            if (!_drawer.DrawerLength.Equals(length))
            {
                _drawer.DrawerLength = length;
            }
        }
    }

    internal bool IsOpen => _drawer?.IsOpen == true || _rail?.IsOverlayOpen == true;

    internal bool Dismiss()
    {
        if (_rail?.IsOverlayOpen == true)
        {
            _rail.Collapse();
            return true;
        }

        if (_drawer is not { IsOpen: true })
        {
            return false;
        }

        _drawer.SetCurrentValue(DrawerPage.IsOpenProperty, false);
        return true;
    }

    private void Toggle(object? sender, RoutedEventArgs args)
    {
        if (_drawer is not { } drawer || !ReferenceEquals(drawer.Drawer, _surface))
        {
            return;
        }

        drawer.IsVisible = true;
        drawer.IsOpen = true;
        Track(drawer.IsOpen);
        Dispatcher.UIThread.Post(FocusSelection, DispatcherPriority.Loaded);
    }

    private void FocusSelection()
    {
        if (_drawer is { IsOpen: true } && _drawer.IsAttachedToVisualTree())
        {
            SelectionTarget()?.Focus();
        }
    }

    private Control? SelectionTarget(NavigationNode? preferred = null)
    {
        if (_menuTemplate is null)
        {
            return _groups is null
                ? _shell.Control.ContainerFromIndex(_shell.CommittedIndex)
                : SectionMenu.FocusTarget(_scroll, preferred);
        }

        var selected = _shell.Control.SelectedItem;
        Control? first = null;
        foreach (var visual in _scroll.GetVisualDescendants())
        {
            if (visual is not Control { IsEffectivelyEnabled: true, IsEffectivelyVisible: true, Focusable: true } item)
            {
                continue;
            }

            first ??= item;
            if (item is Button button && selected is not null && ReferenceEquals(button.CommandParameter, selected))
            {
                return button;
            }
        }

        return first;
    }

    private void OnDrawerChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property != DrawerPage.IsOpenProperty || sender is not DrawerPage drawer)
        {
            return;
        }

        Track(drawer.IsOpen);
        if (!drawer.IsOpen)
        {
            _groups?.Close();
            drawer.IsVisible = false;
            if (_toggle is { IsEffectivelyVisible: true })
            {
                _toggle.Focus();
            }
        }
    }

    private void Track(bool active)
    {
        if (_tracking == active)
        {
            return;
        }

        _tracking = active;
        if (active)
        {
            _owner = _shell.Control as AppShell ?? _shell.Control.FindAncestorOfType<AppShell>();
            _shell.Control.LayoutUpdated += OnLayoutUpdated;
            _owner?.Menu.MenuOpened(this);
        }
        else
        {
            _shell.Control.LayoutUpdated -= OnLayoutUpdated;
            var owner = _owner;
            _owner = null;
            owner?.Menu.MenuClosed(this);
        }
    }

    internal void Deactivate()
    {
        _groups?.Close();
        // A veto can preserve the native open flag but must not keep an invisible menu in Back.
        try
        {
            Dismiss();
        }
        finally
        {
            Track(false);
            if (_drawer is not null)
            {
                _drawer.IsVisible = false;
            }
        }
    }

    private void OnLayoutUpdated(object? sender, EventArgs args)
    {
        if (!_shell.Control.IsEffectivelyVisible)
        {
            Deactivate();
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Escape && args.KeyModifiers == KeyModifiers.None && Dismiss())
        {
            args.Handled = true;
        }
    }

    public void Dispose()
    {
        _surface.PropertyChanged -= OnSurfaceChanged;
        Deactivate();
        ReleaseCustomMenu();
        ClearOverrides();
        _rail?.Dispose();
        if (_toggle is not null && _drawer is not null)
        {
            _toggle.Click -= Toggle;
            _drawer.PropertyChanged -= OnDrawerChanged;
            _drawerInput?.Detach(_drawer);
        }

        _shell.Control.KeyDown -= OnKeyDown;
    }
}
