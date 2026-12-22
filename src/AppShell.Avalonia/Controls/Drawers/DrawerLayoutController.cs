namespace AppShell.Avalonia.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.VisualTree;
using Layouts;

internal sealed class DrawerLayoutController
{
    private readonly DrawerPage _drawer;
    private readonly LayoutRules<DrawerLayout> _layouts;
    private Visual? _source;
    private IDisposable? _breakpoint;
    private IDisposable? _edge;
    private IDisposable? _behavior;
    private IDisposable? _backdropScope;
    private IDisposable? _resizeIndicator;
    private IDisposable? _transition;
    private IDisposable? _maxWidth;
    private IDisposable? _horizontalAlignment;
    private IDisposable? _maxHeight;
    private IDisposable? _verticalAlignment;
    private IDisposable? _length;
    private DrawerResize? _resize;
    private DrawerInputMode? _inputMode;
    private Dictionary<DrawerLayout, double>? _sizes;

    internal DrawerLayoutController(DrawerPage drawer)
    {
        _drawer = drawer;
        _layouts = new LayoutRules<DrawerLayout>(static rule => rule.MinWidth, OnRulesChanged);
        drawer.AttachedToVisualTree += OnAttached;
        drawer.DetachedFromVisualTree += OnDetached;
    }

    internal AvaloniaList<DrawerLayout> Rules => _layouts.Rules;

    private void OnRulesChanged()
    {
        if (_sizes is { Count: > 0 })
        {
            foreach (var key in _sizes.Keys)
            {
                if (!Rules.Contains(key))
                {
                    _sizes.Remove(key);
                }
            }
        }

        if (Rules.Count != 0 && _drawer.IsAttachedToVisualTree())
        {
            Connect();
        }
        else
        {
            Disconnect();
        }
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (Rules.Count != 0)
        {
            Connect();
        }
    }

    private void Connect()
    {
        if (_source is null)
        {
            // Hosted drawers use the entire shell. A DrawerPage inside a local grid uses that page's width.
            _source = ShellDrawers.IsHosted(_drawer) && _drawer.FindAncestorOfType<AppShell>() is { } shell
                ? shell
                : _drawer;
            _source.PropertyChanged += OnSourceChanged;
            _drawer.SizeChanged += OnSizeChanged;
            _drawer.PropertyChanged += OnDrawerChanged;
            _breakpoint = _drawer.SetValue(DrawerPage.DrawerBreakpointLengthProperty, 0d, BindingPriority.Animation);
        }

        if (_inputMode is null && Rules.Any(static rule => rule.IsResizable) &&
            TopLevel.GetTopLevel(_drawer) is { } window)
        {
            _inputMode = DrawerInputMode.For(window);
        }

        Refresh();
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Disconnect();

    private void Disconnect()
    {
        if (_source is null)
        {
            return;
        }

        _source.PropertyChanged -= OnSourceChanged;
        _drawer.SizeChanged -= OnSizeChanged;
        _drawer.PropertyChanged -= OnDrawerChanged;
        _source = null;
        _inputMode = null;
        if (_layouts.Select(-1))
        {
            Apply(null);
        }

        _breakpoint?.Dispose();
        _breakpoint = null;
    }

    private void OnSourceChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == Visual.BoundsProperty || change.Property == AppShell.IsAdaptiveProperty)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        var width = _source is AppShell { IsAdaptive: false } ? -1 : _source!.Bounds.Width;
        if (_layouts.Select(width))
        {
            Apply(_layouts.Current);
        }
    }

    private void Apply(DrawerLayout? rule)
    {
        // A temporary value overlays even a local binding. Disposing it reveals the latest base value.
        _resize?.Cancel();
        Override(ref _edge, DrawerPage.DrawerPlacementProperty, rule?.Placement);
        Override(ref _behavior, DrawerPage.DrawerLayoutBehaviorProperty, rule?.LayoutBehavior);
        Override(ref _backdropScope, Drawer.BackdropScopeProperty, rule?.BackdropScope);
        Override(ref _resizeIndicator, Drawer.ResizeIndicatorProperty, rule?.ResizeIndicator);
        Override(ref _maxWidth, Drawer.MaxWidthProperty, rule?.MaxWidth);
        Override(ref _horizontalAlignment, Drawer.HorizontalAlignmentProperty, rule?.HorizontalAlignment);
        Override(ref _maxHeight, Drawer.MaxHeightProperty, rule?.MaxHeight);
        Override(ref _verticalAlignment, Drawer.VerticalAlignmentProperty, rule?.VerticalAlignment);
        var previous = _transition;
        _transition = rule?.Transition is { } transition
            ? _drawer.SetValue(Drawer.TransitionProperty, transition, BindingPriority.Animation)
            : null;
        previous?.Dispose();
        UpdateLength(rule);
        _drawer.Classes.Set("floating-drawer", rule?.IsFloating == true);
        _drawer.Classes.Set("resizable-drawer", rule?.IsResizable == true);
        if (rule?.IsResizable == true)
        {
            _resize ??= new DrawerResize(_drawer, this, _inputMode);
        }
        else
        {
            _resize?.Dispose();
            _resize = null;
        }
    }

    private void OnDrawerChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == Drawer.ResizeIndicatorProperty || args.Property == DrawerPage.DrawerPlacementProperty)
        {
            _resize?.UpdateIndicator();
        }

        if (args.Property == DrawerPage.DrawerPlacementProperty || args.Property == DrawerPage.IsOpenProperty)
        {
            _resize?.Cancel();
            if (_layouts.Current is { IsResizable: true } rule)
            {
                UpdateLength(rule);
            }
        }
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs args)
    {
        if (_layouts.Current is { IsResizable: true } rule)
        {
            UpdateLength(rule);
        }
    }

    private void UpdateLength(DrawerLayout? rule)
    {
        var length = rule is not null && _sizes is not null && _sizes.TryGetValue(rule, out var saved)
            ? saved
            : rule?.Length;
        if (rule?.IsResizable == true)
        {
            var limit = _drawer.DrawerPlacement is DrawerPlacement.Left or DrawerPlacement.Right
                ? _drawer.Bounds.Width
                : _drawer.Bounds.Height;
            // Only own a length provided by the rule or by a drag. A binding can
            // otherwise change under a local override without raising PropertyChanged.
            if (limit > 0 && length > limit)
            {
                length = limit;
            }
        }

        if (_length is not null && length.HasValue && length.Value.Equals(_drawer.DrawerLength))
        {
            return;
        }

        Override(ref _length, DrawerPage.DrawerLengthProperty, length);
    }

    internal void Resize(double length)
    {
        if (_layouts.Current is { IsResizable: true } rule && !_drawer.DrawerLength.Equals(length))
        {
            (_sizes ??= [])[rule] = length;
            Override(ref _length, DrawerPage.DrawerLengthProperty, length);
        }
    }

    private void Override<T>(ref IDisposable? previous, StyledProperty<T> property, T? value) where T : struct
    {
        var old = previous;
        previous = value is { } current ? _drawer.SetValue(property, current, BindingPriority.Animation) : null;
        old?.Dispose();
    }
}
