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
    private const string DuplicatePresenter = "Use one NavigationItemsPresenter per menu template.";
    private readonly INavigationMenu _shell;
    private AppShell? _owner;
    private bool _tracking;
    private readonly Decorator? _dock;
    private readonly Panel? _overlay;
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
    private IDisposable? _gridHeight;
    private IDisposable? _hiddenDock;
    private (NavigationLayout? Layout, Dock Edge, bool Drawer, bool Floating, bool Rail, bool Overlay) _applied;

    private NavigationMenuHost(INavigationMenu shell, Decorator? dock, Panel? overlay, Border surface,
        ScrollViewer scroll,
        DrawerPage? drawer, Button? toggle, NavigationRail? rail)
    {
        _shell = shell;
        _dock = dock;
        _overlay = overlay;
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

        return new NavigationMenuHost(shell, dock, scope.Find(AppShell.DrawersPart) as Panel,
            surface, scroll, drawer, toggle, rail);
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
            var focused = MenuFocus();
            do
            {
                _applyAgain = false;
                ApplyCore();
                if (!_applyAgain)
                {
                    RefreshMenu(focused);
                }
            } while (_applyAgain);
        }
        finally
        {
            _applying = false;
        }
    }

    private void ApplyCore()
    {
        var layout = _shell.CurrentLayout;
        var edge = _shell.Control.TabStripPlacement;
        var vertical = edge is Dock.Left or Dock.Right;
        var kind = _shell.NavigationMenu;
        var drawer = kind is NavigationMenu.Drawer or NavigationMenu.Launcher ? _drawer : null;
        var overlay = kind == NavigationMenu.Dock ? _overlay : null;
        var floating = _shell.IsNavigationFloating || kind == NavigationMenu.Dock;

        var rail = drawer is null && _rail?.IsActive == true;
        var dock = drawer is null && !rail && overlay is null ? _dock : null;
        if ((drawer is not null) != ReferenceEquals(_drawer?.Drawer, _surface) ||
            rail != (_rail?.HasPane == true) || (dock is not null) != ReferenceEquals(_dock?.Child, _surface) ||
            (_overlay is not null && (overlay is not null) != ReferenceEquals(_surface.Parent, _overlay)))
        {
            if (_drawer?.IsOpen == true)
            {
                Dismiss();
            }

            // A grouped menu will be replaced below. Moving it through the new parent first
            // would attach its rows and icons just to detach them again.
            if (_groups is not null && Presenter is null)
            {
                _groups.Close();
                _scroll.Content = null;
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
            if (_overlay is not null && ReferenceEquals(_surface.Parent, _overlay))
            {
                _overlay.Children.Remove(_surface);
            }

            if (overlay is not null)
            {
                // Insert above the page but below application drawers, including ones already open.
                var index = 0;
                while (index < overlay.Children.Count && overlay.Children[index] is not DrawerPage)
                {
                    index++;
                }

                overlay.Children.Insert(index, _surface);
            }
            else if (drawer is not null)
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

        if (overlay is not null && !_shell.IsNavigationEffectivelyVisible)
        {
            _hiddenDock ??= _surface.SetValue(Visual.IsVisibleProperty, false, BindingPriority.Animation);
        }
        else if (_hiddenDock is not null)
        {
            _hiddenDock.Dispose();
            _hiddenDock = null;
        }

        ApplyGeometry(layout, vertical, drawer is not null, floating);
        if (kind == NavigationMenu.Grid || _gridHeight is not null)
        {
            UpdateGridHeight();
        }

        _surface.Classes.Set("default-surface", _surface.Theme is null);
        _surface.Classes.Set("floating", floating);
        _surface.Classes.Set("segmented", kind == NavigationMenu.Segmented);
        _surface.Classes.Set("sidebar",
            kind is NavigationMenu.Sidebar or NavigationMenu.Tree or NavigationMenu.Accordion && vertical && !rail);
        _surface.Classes.Set("rail", _shell.NavigationMenu == NavigationMenu.Rail && vertical && !rail);
        _scroll.VerticalScrollBarVisibility =
            vertical || drawer is not null || kind == NavigationMenu.Grid
                ? ScrollBarVisibility.Auto
                : ScrollBarVisibility.Disabled;
        if (_shell.Control.ItemsPanelRoot is NavigationOverflowPanel panel)
        {
            panel.ApplyLayout(_shell);
        }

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
    internal NavigationItemsPresenter? Presenter { get; private set; }
    internal bool UsesCustomMenu => _menuTemplate is not null && Presenter is null;
    internal bool GroupOpen => _groups?.IsOpen == true;
    internal bool BackInGroup() => _groups?.Back() == true;

    internal void SelectionChanged()
    {
        _groups?.SelectionChanged();
        if (_groups is not null && (Presenter?.Child ?? _scroll.Content) is NavigationOverflowPanel panel)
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
            var replaced = !ReferenceEquals(_menuTemplate, template);
            if (replaced)
            {
                ShowCustomMenu(template);
            }

            if (Presenter is { } presenter)
            {
                RefreshStandardMenu(focused, replaced || presenter.Child is null);
            }
            else if (replaced)
            {
                RestoreFocus(focused);
            }

            return;
        }

        var wasCustom = _menuTemplate is not null;
        if (wasCustom)
        {
            ReleaseCustomMenu();
        }

        RefreshStandardMenu(focused, wasCustom);
    }

    private void SetMenuContent(object? content)
    {
        if (Presenter is not null)
        {
            Presenter.Child = (Control?)content;
        }
        else
        {
            _scroll.Content = content;
        }
    }

    private void RefreshStandardMenu((bool Within, NavigationNode? Node) focused, bool wasCustom)
    {
        if (_shell.Control is not AppShell shell)
        {
            if (wasCustom)
            {
                SetMenuContent(_flatMenu);
                ((ShellNavigationView)_shell.Control).RefreshItemTemplates();
                RestoreFocus(focused);
            }

            return;
        }

        _groups?.Close();
        var mode = shell.CurrentLayout?.GroupDisplay ?? GroupDisplay.Auto;
        var presentation = shell.PresentedMenu;
        var usesSections = presentation is NavigationMenu.Tree or NavigationMenu.Accordion or
            NavigationMenu.DualRail or NavigationMenu.Grid or NavigationMenu.Launcher or
            NavigationMenu.Radial or NavigationMenu.MegaMenu or NavigationMenu.Stepper;
        if (!usesSections &&
            (!shell.HasGroups || mode == GroupDisplay.Flat || presentation == NavigationMenu.Segmented))
        {
            if (wasCustom || _groups is not null)
            {
                _groups = null;
                SetMenuContent(_flatMenu);
                shell.Tabs.RefreshRealizedTabs();
                RestoreFocus(focused);
            }

            return;
        }

        if (mode == GroupDisplay.Auto)
        {
            mode = shell.PresentedMenu switch
            {
                NavigationMenu.Drawer or NavigationMenu.Sidebar or NavigationMenu.Tree or NavigationMenu.Accordion =>
                    GroupDisplay.Inline,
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

        SetMenuContent(_groups.Build());
        RestoreFocus(focused);
    }

    internal bool AttachPresenter(NavigationItemsPresenter presenter)
    {
        if (_menuTemplate is null || !_scroll.IsVisualAncestorOf(presenter))
        {
            return false;
        }

        if (Presenter is not null)
        {
            throw new InvalidOperationException(DuplicatePresenter);
        }

        Presenter = presenter;
        // Moving the surface reattaches the presenter before the new layout has settled.
        // Apply refreshes it once after the move. Later attachments need their own refresh.
        if (!_applying)
        {
            RefreshStandardMenu(default, true);
        }

        return true;
    }

    internal void DetachPresenter(NavigationItemsPresenter presenter)
    {
        if (!ReferenceEquals(Presenter, presenter))
        {
            return;
        }

        _groups?.Close();
        var wasFlat = _groups is null;
        _groups = null;
        Presenter = null;
        if (wasFlat && _shell.Control is AppShell shell)
        {
            // Release realized headers while their template bindings still have a visual owner.
            shell.Tabs.RefreshRealizedTabs();
        }

        presenter.Child = null;
    }

    internal void RefreshPresenter(bool templateChanged)
    {
        if (_groups is not null && templateChanged)
        {
            RefreshGroups();
            return;
        }

        var current = _groups is null ? _shell.Control.ItemsPanelRoot : Presenter?.Child;
        if (current is NavigationOverflowPanel panel)
        {
            panel.ApplyLayout(_shell);
        }

        if (templateChanged && _shell.Control is AppShell shell)
        {
            shell.Tabs.RefreshRealizedTabs();
        }
        else if (templateChanged && _shell.Control is ShellNavigationView view)
        {
            view.RefreshItemTemplates();
        }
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
        if (Presenter is { } presenter)
        {
            DetachPresenter(presenter);
        }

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
        var edge = _shell.Control.TabStripPlacement;
        var over = _shell.NavigationMenu == NavigationMenu.Dock && _overlay is not null;
        var next = (layout, edge, drawer, floating, rail, over);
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
                : over && vertical
                    ? edge == Dock.Left ? HorizontalAlignment.Left : HorizontalAlignment.Right
                    : layout?.HorizontalAlignment ?? (center && !vertical ? HorizontalAlignment.Center : null));
        SetOptional(Layoutable.VerticalAlignmentProperty,
            over && !vertical
                ? edge == Dock.Top ? VerticalAlignment.Top : VerticalAlignment.Bottom
                : layout?.VerticalAlignment ?? (center && vertical ? VerticalAlignment.Center : null));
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

    internal void UpdateGridHeight()
    {
        // A long grid must leave room for the page unless the application set an explicit height.
        var height = _shell.Control.Bounds.Height;
        if (_shell.NavigationMenu == NavigationMenu.Grid && height > 0 &&
            _shell.Control.TabStripPlacement is Dock.Top or Dock.Bottom &&
            double.IsNaN(_shell.CurrentLayout?.Height ?? double.NaN))
        {
            var limit = Math.Floor(height / 2);
            if (_surface.MaxHeight <= limit && _gridHeight is null || _surface.MaxHeight.Equals(limit))
            {
                return;
            }

            _gridHeight?.Dispose();
            _gridHeight = _surface.SetValue(Layoutable.MaxHeightProperty, Math.Min(_surface.MaxHeight, limit),
                BindingPriority.Animation);
            return;
        }

        _gridHeight?.Dispose();
        _gridHeight = null;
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
            var fallback = _shell.NavigationMenu == NavigationMenu.Launcher ? limit : DefaultDrawerLength;
            var length = Math.Min(limit, double.IsNaN(requested) ? fallback : requested);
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
            if (_groups?.Search is { } search)
            {
                _scroll.ScrollToHome();
                if (TopLevel.GetTopLevel(search) is Window)
                {
                    search.Focus();
                }

                return;
            }

            SelectionTarget()?.Focus();
        }
    }

    private Control? SelectionTarget(NavigationNode? preferred = null)
    {
        if (!UsesCustomMenu)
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
            _groups?.DrawerClosed();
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
        _gridHeight?.Dispose();
        _hiddenDock?.Dispose();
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
