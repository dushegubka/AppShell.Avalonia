namespace AppShell.Avalonia.Navigation.Regions;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Logging;
using global::Avalonia.VisualTree;

/// <summary>Projects models only. Native pages and their scopes always stay with the stack.</summary>
internal sealed class RegionHistoryBinding
{
    private const string SourceConflict =
        "RegionHistory.Source requires an ItemsControl without an ItemsSource binding or local items.";

    private static readonly AttachedProperty<RegionHistoryBinding?> _bindingProperty =
        AvaloniaProperty.RegisterAttached<RegionHistoryBinding, ItemsControl, RegionHistoryBinding?>("Binding");

    private readonly ItemsControl _items;
    private readonly NavigationRegion _region;
    private Visual? _parent;
    private object[] _models = [];
    private IDisposable? _projection;

    private RegionHistoryBinding(ItemsControl items, NavigationRegion region)
    {
        _items = items;
        _region = region;
        items.AttachedToVisualTree += OnAttached;
        items.DetachedFromVisualTree += OnDetached;
        if (items.IsAttachedToVisualTree())
        {
            Connect();
        }
    }

    internal static void Changed(ItemsControl items, AvaloniaPropertyChangedEventArgs args)
    {
        if (items.GetValue(_bindingProperty) is { } previous)
        {
            previous.Disconnect();
            items.AttachedToVisualTree -= previous.OnAttached;
            items.DetachedFromVisualTree -= previous.OnDetached;
            items.ClearValue(_bindingProperty);
        }

        if (args.NewValue is NavigationRegion next)
        {
            if (items.IsSet(ItemsControl.ItemsSourceProperty) || items.Items.Count != 0)
            {
                if (args.Priority == BindingPriority.LocalValue)
                {
                    items.ClearValue(RegionHistory.SourceProperty);
                    throw new InvalidOperationException(SourceConflict);
                }

                Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(items, SourceConflict);
            }

            items.SetValue(_bindingProperty, new RegionHistoryBinding(items, next));
        }
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs args) => Connect();
    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs args) => Disconnect();

    private void Connect()
    {
        _parent = _items.GetVisualParent();
        if (_parent is not null)
        {
            _parent.PropertyChanged += LayoutChanged;
        }

        _items.PropertyChanged += LayoutChanged;
        _region.HistoryChanged += Refresh;
        Refresh();
    }

    private void Disconnect()
    {
        if (_parent is not null)
        {
            _parent.PropertyChanged -= LayoutChanged;
            _parent = null;
        }

        _items.PropertyChanged -= LayoutChanged;
        _region.HistoryChanged -= Refresh;
        ReleaseProjection();
    }

    private void ReleaseProjection()
    {
        var previous = _projection;
        _projection = null;
        _models = [];
        previous?.Dispose();
    }

    private void LayoutChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == ItemsControl.ItemsSourceProperty || args.Property == Visual.BoundsProperty ||
            args.Property == RegionHistory.MinPaneWidthProperty ||
            args.Property == RegionHistory.MaxVisiblePanesProperty)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        // A later application binding owns its value, including null. Do not replace or clear it.
        if (!ReferenceEquals(_items.ItemsSource, _models) &&
            (_items.IsSet(ItemsControl.ItemsSourceProperty) || _items.Items.Count != 0))
        {
            // Avalonia can retain the displaced style value until the local source is cleared.
            var hidden = _models;
            ReleaseProjection();
            Array.Clear(hidden);
            return;
        }

        var stack = _region.Session.ObservedSection?.NavigationStack;
        var width = _parent?.Bounds.Width ?? 0;
        var available = (int)Math.Min(RegionHistory.GetMaxVisiblePanes(_items),
            width / RegionHistory.GetMinPaneWidth(_items));
        var end = (stack?.Count ?? 0) - 1;
        var count = Math.Max(0, Math.Min(end, available - 1));
        var start = end - count;
        var models = _models;
        var index = 0;
        for (var entry = start; entry < end; entry++)
        {
            var page = stack![entry];
            var model = page is ContentPage { Content: { } content } && content is not Control
                ? content
                : page.DataContext;
            if (model is null or Control)
            {
                continue;
            }

            if (index >= models.Length || !ReferenceEquals(models[index], model))
            {
                if (ReferenceEquals(models, _models))
                {
                    models = new object[count];
                    Array.Copy(_models, models, index);
                }

                models[index] = model;
            }

            index++;
        }

        if (models.Length != index)
        {
            Array.Resize(ref models, index);
        }

        if (!ReferenceEquals(models, _models))
        {
            _models = models;
            var previous = _projection;
            _projection = _items.SetValue(ItemsControl.ItemsSourceProperty, models, BindingPriority.Style);
            previous?.Dispose();
        }
    }
}
