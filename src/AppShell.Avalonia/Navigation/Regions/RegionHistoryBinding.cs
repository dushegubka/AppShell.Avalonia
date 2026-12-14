namespace AppShell.Avalonia.Navigation.Regions;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;

/// <summary>Projects models only. Native pages and their scopes always stay with the stack.</summary>
internal sealed class RegionHistoryBinding
{
    private static readonly AttachedProperty<RegionHistoryBinding?> _bindingProperty =
        AvaloniaProperty.RegisterAttached<RegionHistoryBinding, ItemsControl, RegionHistoryBinding?>("Binding");

    private readonly ItemsControl _items;
    private readonly NavigationRegion _region;
    private Visual? _parent;
    private object[] _models = [];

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
        _models = [];
        _items.ClearValue(ItemsControl.ItemsSourceProperty);
    }

    private void LayoutChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == Visual.BoundsProperty || args.Property == AppShell.PaneWidthProperty ||
            args.Property == AppShell.MaxPanesProperty)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        var stack = _region.Session.ObservedSection?.NavigationStack;
        var width = _parent?.Bounds.Width ?? 0;
        var available = (int)Math.Min(AppShell.GetMaxPanes(_items), width / AppShell.GetPaneWidth(_items));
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
            _items.ItemsSource = models;
        }
    }
}
