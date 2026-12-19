namespace AppShell.Avalonia.Controls.Layouts;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Threading;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using Overflow;
using Sections;

/// <summary>Moves only the existing section menu between a dock and a native drawer.</summary>
internal sealed class NavigationMenuHost : IDisposable
{
    private const double DefaultDrawerLength = 320;
    private readonly INavigationMenu _shell;
    private AppShell? _owner;
    private bool _tracking;
    private readonly TransitioningContentControl? _content;
    private readonly Decorator _dock;
    private readonly Border _surface;
    private readonly ScrollViewer _scroll;
    private readonly DrawerPage _drawer;
    private readonly Button _toggle;
    private readonly object? _flatMenu;
    private SectionMenu? _groups;
    private NavigationRail? _rail;

    private NavigationMenuHost(INavigationMenu shell, Decorator dock, Border surface, ScrollViewer scroll,
        DrawerPage drawer, Button toggle, TransitioningContentControl? content)
    {
        _shell = shell;
        _content = content;
        _dock = dock;
        _surface = surface;
        _scroll = scroll;
        _flatMenu = scroll.Content;
        _drawer = drawer;
        _toggle = toggle;
        _toggle.Click += Toggle;
        _drawer.PropertyChanged += OnDrawerChanged;
        _shell.Control.KeyDown += OnKeyDown;
    }

    internal static NavigationMenuHost? Connect(INavigationMenu shell, INameScope scope)
    {
        if (scope.Find<Decorator>("PART_NavigationDock") is not { } dock ||
            scope.Find<Border>("PART_NavigationSurface") is not { } surface ||
            scope.Find<ScrollViewer>("PART_NavigationScroll") is not { } scroll ||
            scope.Find<DrawerPage>("PART_NavigationDrawer") is not { } drawer ||
            scope.Find<Button>("PART_NavigationToggle") is not { } toggle)
        {
            return null;
        }

        var host = new NavigationMenuHost(shell, dock, surface, scroll, drawer, toggle,
            scope.Find<TransitioningContentControl>("PART_SectionContent"));
        if (shell.Control is AppShell owner && scope.Find<SplitView>("PART_NavigationRail") is { } split)
        {
            host._rail = new NavigationRail(owner, split, scope);
        }

        host.Apply();
        return host;
    }

    internal void SetDirection(int from, int to)
    {
        if (_content is not null)
        {
            _content.IsTransitionReversed = to < from;
        }
    }

    internal void Apply()
    {
        var focused = FocusedNode();
        var layout = _shell.CurrentLayout;
        var edge = _shell.Control.TabStripPlacement;
        var vertical = edge is Dock.Left or Dock.Right;
        var drawer = _shell.NavigationMenu == NavigationMenu.Drawer;
        var floating = _shell.IsNavigationFloating;

        var rail = _rail?.IsActive == true;
        if (drawer != ReferenceEquals(_drawer.Drawer, _surface) || rail != (_rail?.HasPane == true))
        {
            if (_drawer.IsOpen)
            {
                Dismiss();
            }

            _dock.Child = null;
            _drawer.Drawer = null;
            _rail?.SetPane(rail ? _surface : null);
            if (drawer)
            {
                _drawer.Drawer = _surface;
            }
            else if (!rail)
            {
                _dock.Child = _surface;
            }
        }

        _toggle.IsVisible = drawer && _shell.IsNavigationEffectivelyVisible;
        _dock.IsVisible = !drawer && !rail && _shell.IsNavigationEffectivelyVisible;
        if (!_shell.IsNavigationEffectivelyVisible)
        {
            Dismiss();
        }

        _surface.Theme = layout?.Theme;
        _surface.Classes.Set("default-surface", layout?.Theme is null);
        _surface.Classes.Set("floating", floating);
        _surface.Classes.Set("sidebar", _shell.NavigationMenu == NavigationMenu.Sidebar && vertical && !rail);
        _surface.Classes.Set("rail", _shell.NavigationMenu == NavigationMenu.Rail && vertical && !rail);
        _scroll.VerticalScrollBarVisibility =
            vertical || drawer ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        if (_shell.Control.ItemsPanelRoot is NavigationOverflowPanel panel)
        {
            panel.ApplyLayout(_shell);
        }

        RefreshGroups(focused);
        ApplyGeometry(layout, vertical, drawer, floating);
        _rail?.Apply();
        Track(IsOpen);
        if (drawer)
        {
            _toggle.HorizontalAlignment = edge == Dock.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            DockPanel.SetDock(_toggle, edge == Dock.Bottom ? Dock.Bottom : Dock.Top);
            _drawer.DrawerPlacement = edge switch
            {
                Dock.Top => DrawerPlacement.Top,
                Dock.Bottom => DrawerPlacement.Bottom,
                Dock.Right => DrawerPlacement.Right,
                _ => DrawerPlacement.Left
            };
            UpdateDrawerLength();
        }
    }

    internal bool UsesGroups => _groups is not null;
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

    private NavigationNode? FocusedNode() => _scroll.IsKeyboardFocusWithin &&
                                             TopLevel.GetTopLevel(_scroll)?.FocusManager.GetFocusedElement() is Button
                                             {
                                                 DataContext: NavigationNode node
                                             }
        ? node
        : null;

    internal void RefreshGroups() => RefreshGroups(FocusedNode());

    private void RefreshGroups(NavigationNode? focused)
    {
        if (_shell.Control is not AppShell shell)
        {
            return;
        }

        _groups?.Close();
        var mode = shell.CurrentLayout?.GroupDisplay ?? GroupDisplay.Auto;
        if (!shell.HasGroups || mode == GroupDisplay.Flat)
        {
            if (_groups is not null)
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

        var wasFlat = _groups is null;
        _groups = new SectionMenu(shell, mode);
        if (wasFlat)
        {
            shell.Tabs.RefreshRealizedTabs();
        }

        _scroll.Content = _groups.Build();
        RestoreFocus(focused);
    }

    private void RestoreFocus(NavigationNode? focused)
    {
        if (focused is null)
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

            if (_toggle.IsVisible && !_drawer.IsOpen)
            {
                _toggle.Focus(NavigationMethod.Tab);
                return;
            }

            if (_groups is null)
            {
                _shell.Control.ContainerFromIndex(_shell.CommittedIndex)?.Focus(NavigationMethod.Tab);
                return;
            }

            SectionMenu.FocusTarget(_scroll, focused)?.Focus(NavigationMethod.Tab);
        }, DispatcherPriority.Loaded);
    }

    private void ApplyGeometry(NavigationLayout? layout, bool vertical, bool drawer, bool floating)
    {
        // The animated SplitView slot owns the rail width, including with a fixed-width surface theme.
        var rail = _rail?.HasPane == true;
        var width = drawer && vertical || double.IsNaN(layout?.Width ?? double.NaN) ? null : layout?.Width;
        SetOptional(Layoutable.WidthProperty, rail ? double.NaN : width);
        SetOptional(Layoutable.HeightProperty, drawer && !vertical || double.IsNaN(layout?.Height ?? double.NaN)
            ? null
            : layout?.Height);
        SetOptional(Layoutable.MarginProperty, layout?.Margin);
        SetOptional(Decorator.PaddingProperty, layout?.Padding);
        SetOptional(Border.CornerRadiusProperty, layout?.CornerRadius);
        var center = floating && !drawer && layout?.Theme is null;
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
            _surface.SetValue(property, assigned);
        }
        else
        {
            _surface.ClearValue(property);
        }
    }

    internal void UpdateDrawerLength()
    {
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

    internal bool IsOpen => _drawer.IsOpen || _rail?.IsOverlayOpen == true;

    internal bool Dismiss()
    {
        if (_rail?.IsOverlayOpen == true)
        {
            _rail.Collapse();
            return true;
        }

        if (!_drawer.IsOpen)
        {
            return false;
        }

        _drawer.SetCurrentValue(DrawerPage.IsOpenProperty, false);
        return true;
    }

    private void Toggle(object? sender, RoutedEventArgs args)
    {
        _drawer.IsVisible = true;
        _drawer.IsOpen = true;
        Track(_drawer.IsOpen);
        Dispatcher.UIThread.Post(FocusSelection, DispatcherPriority.Loaded);
    }

    private void FocusSelection()
    {
        if (_drawer.IsOpen && _drawer.IsAttachedToVisualTree())
        {
            if (_groups is null)
            {
                _shell.Control.ContainerFromIndex(_shell.CommittedIndex)?.Focus();
                return;
            }

            SectionMenu.FocusTarget(_scroll)?.Focus();
        }
    }

    private void OnDrawerChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property != DrawerPage.IsOpenProperty)
        {
            return;
        }

        Track(_drawer.IsOpen);
        if (!_drawer.IsOpen)
        {
            _groups?.Close();
            _drawer.IsVisible = false;
            if (_toggle.IsEffectivelyVisible)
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
            _owner?.MenuOpened(this);
        }
        else
        {
            _shell.Control.LayoutUpdated -= OnLayoutUpdated;
            var owner = _owner;
            _owner = null;
            owner?.MenuClosed(this);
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
            _drawer.IsVisible = false;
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
        // The next control template can attach this same section immediately.
        if (_content is not null)
        {
            _content.PageTransition = null;
            _content.Content = null;
        }

        Deactivate();
        _rail?.Dispose();
        _toggle.Click -= Toggle;
        _drawer.PropertyChanged -= OnDrawerChanged;
        _shell.Control.KeyDown -= OnKeyDown;
    }
}
