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

/// <summary>Moves only the existing section menu between a dock and a native drawer.</summary>
internal sealed class NavigationMenuHost : IDisposable
{
    private const double DefaultDrawerLength = 320;
    private readonly AppShell _shell;
    private readonly TransitioningContentControl? _content;
    private readonly Decorator _dock;
    private readonly Border _surface;
    private readonly ScrollViewer _scroll;
    private readonly DrawerPage _drawer;
    private readonly Button _toggle;

    private NavigationMenuHost(AppShell shell, Decorator dock, Border surface, ScrollViewer scroll,
        DrawerPage drawer, Button toggle, TransitioningContentControl? content)
    {
        _shell = shell;
        _content = content;
        _dock = dock;
        _surface = surface;
        _scroll = scroll;
        _drawer = drawer;
        _toggle = toggle;
        _toggle.Click += Toggle;
        _drawer.PropertyChanged += OnDrawerChanged;
        _drawer.KeyDown += OnKeyDown;
    }

    internal static NavigationMenuHost? Connect(AppShell shell, INameScope scope)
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
        var layout = _shell.CurrentLayout;
        var edge = _shell.TabStripPlacement;
        var vertical = edge is Dock.Left or Dock.Right;
        var drawer = _shell.NavigationMenu == NavigationMenu.Drawer;
        var floating = _shell.IsNavigationFloating;

        if (drawer != ReferenceEquals(_drawer.Drawer, _surface))
        {
            Dismiss();
            if (drawer)
            {
                _dock.Child = null;
                _drawer.Drawer = _surface;
            }
            else
            {
                _drawer.Drawer = null;
                _dock.Child = _surface;
            }
        }

        _toggle.IsVisible = drawer && _shell.IsNavigationEffectivelyVisible;
        _dock.IsVisible = !drawer && _shell.IsNavigationEffectivelyVisible;
        if (!_shell.IsNavigationEffectivelyVisible)
        {
            Dismiss();
        }

        _surface.Theme = layout?.Theme;
        _surface.Classes.Set("default-surface", layout?.Theme is null);
        _surface.Classes.Set("floating", floating);
        _surface.Classes.Set("sidebar", _shell.NavigationMenu == NavigationMenu.Sidebar && vertical);
        _surface.Classes.Set("rail", _shell.NavigationMenu == NavigationMenu.Rail && vertical);
        _scroll.VerticalScrollBarVisibility =
            vertical || drawer ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        if (_shell.ItemsPanelRoot is NavigationOverflowPanel panel)
        {
            panel.ApplyLayout(_shell);
        }

        ApplyGeometry(layout, vertical, drawer, floating);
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

    private void ApplyGeometry(NavigationLayout? layout, bool vertical, bool drawer, bool floating)
    {
        SetOptional(Layoutable.WidthProperty, drawer && vertical || double.IsNaN(layout?.Width ?? double.NaN)
            ? null
            : layout?.Width);
        SetOptional(Layoutable.HeightProperty, drawer && !vertical || double.IsNaN(layout?.Height ?? double.NaN)
            ? null
            : layout?.Height);
        SetOptional(Layoutable.MarginProperty, layout?.Margin);
        SetOptional(Decorator.PaddingProperty, layout?.Padding);
        SetOptional(Border.CornerRadiusProperty, layout?.CornerRadius);
        var center = floating && !drawer && layout?.Theme is null;
        SetOptional(Layoutable.HorizontalAlignmentProperty,
            layout?.HorizontalAlignment ?? (center && !vertical ? HorizontalAlignment.Center : null));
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
        var vertical = _shell.TabStripPlacement is Dock.Left or Dock.Right;
        var limit = vertical ? _shell.Bounds.Width : _shell.Bounds.Height;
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

    internal bool IsOpen => _drawer.IsOpen;

    internal bool Dismiss()
    {
        if (!_drawer.IsOpen)
        {
            return false;
        }

        _drawer.IsOpen = false;
        return true;
    }

    private void Toggle(object? sender, RoutedEventArgs args)
    {
        _drawer.IsVisible = true;
        _drawer.IsOpen = true;
        Dispatcher.UIThread.Post(FocusSelection, DispatcherPriority.Loaded);
    }

    private void FocusSelection()
    {
        if (_drawer.IsOpen && _drawer.IsAttachedToVisualTree())
        {
            _shell.ContainerFromIndex(_shell.SelectedIndex)?.Focus();
        }
    }

    private void OnDrawerChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property != DrawerPage.IsOpenProperty)
        {
            return;
        }

        _shell.AttachedSession?.Publish();
        if (!_drawer.IsOpen)
        {
            _drawer.IsVisible = false;
            if (_toggle.IsEffectivelyVisible)
            {
                _toggle.Focus();
            }
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Escape && Dismiss())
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

        Dismiss();
        _toggle.Click -= Toggle;
        _drawer.PropertyChanged -= OnDrawerChanged;
        _drawer.KeyDown -= OnKeyDown;
    }
}
