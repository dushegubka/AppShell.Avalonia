namespace AppShell.Avalonia.Controls.Drawers;

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Contracts;

/// <summary>Opening order belongs to the collection, independently of the current control template.</summary>
internal sealed class ShellDrawers : ObservableCollection<DrawerPage>
{
    private const string AlreadyHosted = "A DrawerPage may belong to only one drawer host.";
    private const string DrawerClass = "shell-drawer";

    private static readonly AttachedProperty<bool> _claimedProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, bool>("IsShellDrawer", typeof(ShellDrawers));

    internal static bool IsHosted(DrawerPage drawer) => drawer.GetValue(_claimedProperty);

    private readonly AppShell _shell;
    private readonly DrawerContentLayout _layout = new();
    private readonly List<DrawerPage> _open = [];
    private Panel? _host;
    private TopLevel? _window;

    internal ShellDrawers(AppShell shell, Panel? host, Control? content)
    {
        _shell = shell;
        SetHost(host, content);
    }

    protected override void InsertItem(int index, DrawerPage item)
    {
        Claim(item);
        base.InsertItem(index, item);
    }

    protected override void SetItem(int index, DrawerPage item)
    {
        if (!ReferenceEquals(this[index], item))
        {
            Claim(item);
            base.SetItem(index, item);
        }
    }

    private void Claim(DrawerPage drawer)
    {
        CheckReentrancy();
        ArgumentNullException.ThrowIfNull(drawer);
        if (drawer.Parent is not null || IsHosted(drawer))
        {
            throw new InvalidOperationException(AlreadyHosted);
        }

        // ObservableCollection publishes Count before the collection change.
        drawer.SetValue(_claimedProperty, true);
    }

    protected override void ClearItems()
    {
        CheckReentrancy();
        foreach (var drawer in this)
        {
            Release(drawer);
        }

        base.ClearItems();
    }

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        if (args.Action != NotifyCollectionChangedAction.Move)
        {
            if (args.OldItems is [DrawerPage previous])
            {
                Release(previous);
            }

            if (args.NewItems is [DrawerPage drawer])
            {
                drawer.PropertyChanged += OnDrawerChanged;
                if (drawer.IsOpen)
                {
                    _open.Add(drawer);
                }

                Mount(drawer);
            }

            Update();
        }

        base.OnCollectionChanged(args);
    }

    private void Release(DrawerPage drawer)
    {
        drawer.PropertyChanged -= OnDrawerChanged;
        _open.Remove(drawer);
        Unmount(drawer);
        drawer.ClearValue(_claimedProperty);
    }

    internal void SetHost(Panel? host, Control? content)
    {
        if (ReferenceEquals(_host, host))
        {
            return;
        }

        if (_host is not null)
        {
            foreach (var drawer in this)
            {
                Unmount(drawer);
            }
        }

        _host = host;
        _layout.Attach(content);
        if (host is not null)
        {
            foreach (var drawer in this)
            {
                Mount(drawer);
            }

            foreach (var drawer in _open)
            {
                BringToFront(drawer);
            }
        }

        Update();
    }

    private void Mount(DrawerPage drawer)
    {
        if (_host is not null)
        {
            drawer.Classes.Add(DrawerClass);
            drawer.AddHandler(InputElement.ScrollGestureEvent, OnScrollBoundary);
            _host.Children.Add(drawer);
        }
    }

    private void Unmount(DrawerPage drawer)
    {
        if (_host is not null)
        {
            _host.Children.Remove(drawer);
            drawer.RemoveHandler(InputElement.ScrollGestureEvent, OnScrollBoundary);
            drawer.Classes.Remove(DrawerClass);
        }
    }

    private static void OnScrollBoundary(object? sender, ScrollGestureEventArgs args)
    {
        // Only unconsumed gestures reach the drawer. The recognizer adjusts the initial
        // delta for its drag threshold, so use the drawer's swipe axis even for small steps.
        if (sender is not DrawerPage { IsOpen: true, IsGestureEnabled: true } drawer ||
            args.Source is not ScrollContentPresenter presenter)
        {
            return;
        }

        var canScroll = drawer.DrawerPlacement is DrawerPlacement.Top or DrawerPlacement.Bottom
            ? presenter.CanVerticallyScroll && presenter.Extent.Height > presenter.Viewport.Height
            : presenter.CanHorizontallyScroll && presenter.Extent.Width > presenter.Viewport.Width;
        if (canScroll)
        {
            args.Handled = true;
            args.ShouldEndScrollGesture = true;
        }
    }

    private void Update()
    {
        _layout.Update(this);
        _shell.UpdateDrawerBackdrop(Top);
        ObserveWindow(_shell.AttachedSession is null ? null : TopLevel.GetTopLevel(_shell));
        _shell.AttachedSession?.Publish();
    }

    internal void ObserveWindow(TopLevel? window)
    {
        if (Top is null)
        {
            window = null;
        }

        if (ReferenceEquals(window, _window))
        {
            return;
        }

        _window?.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
        _window = window;
        _window?.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    }

    private void BringToFront(DrawerPage drawer)
    {
        if (_host is null || !ReferenceEquals(drawer.Parent, _host))
        {
            return;
        }

        var children = _host.Children;
        var index = children.IndexOf(drawer);
        if (index >= 0 && index < children.Count - 1)
        {
            children.Move(index, children.Count - 1);
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Escape && args.KeyModifiers == KeyModifiers.None &&
            _shell.IsEffectivelyVisible && _shell.IsEffectivelyEnabled && !_shell.Menu.HasOpenMenu &&
            _shell.AttachedSession?.Overlays.CanDismissTop != true && Dismiss() is not null)
        {
            args.Handled = true;
        }
    }

    private void OnDrawerChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (sender is not DrawerPage drawer)
        {
            return;
        }

        if (change.Property == DrawerPage.IsOpenProperty)
        {
            _open.Remove(drawer);
            if (drawer.IsOpen)
            {
                _open.Add(drawer);
                BringToFront(drawer);
            }
        }
        else if (change.Property == Drawer.BackdropScopeProperty || change.Property == DrawerPage.BackdropBrushProperty)
        {
            if (drawer.IsOpen)
            {
                _shell.UpdateDrawerBackdrop(Top);
            }

            return;
        }
        else if (change.Property == DrawerPage.DisplayModeProperty ||
                 change.Property == DrawerPage.DrawerLengthProperty ||
                 change.Property == DrawerPage.CompactDrawerLengthProperty ||
                 change.Property == DrawerPage.DrawerPlacementProperty)
        {
            _layout.Update(this);
            if (change.Property == DrawerPage.DisplayModeProperty)
            {
                _shell.UpdateDrawerBackdrop(Top);
            }

            return;
        }
        else if (change.Property != DrawerPage.DrawerBehaviorProperty && change.Property != Visual.IsVisibleProperty)
        {
            return;
        }

        Update();
    }

    internal DrawerPage? Top
    {
        get
        {
            if (_host is null)
            {
                return null;
            }

            for (var index = _open.Count - 1; index >= 0; index--)
            {
                var drawer = _open[index];
                if (drawer.IsVisible && drawer.IsOpen && drawer.DrawerBehavior != DrawerBehavior.Locked)
                {
                    return drawer;
                }
            }

            return null;
        }
    }

    internal NavigationResult? Dismiss()
    {
        if (Top is not { } drawer)
        {
            return null;
        }

        drawer.SetCurrentValue(DrawerPage.IsOpenProperty, false);
        return drawer.IsOpen ? NavigationResult.Rejected : NavigationResult.Completed;
    }
}
