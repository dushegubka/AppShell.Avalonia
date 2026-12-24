namespace AppShell.Avalonia.Navigation.Regions;

using global::Avalonia;
using global::Avalonia.Controls;

/// <summary>Projects preceding page ViewModels into an ItemsControl. Leave ItemsSource free for this projection.</summary>
public sealed class RegionHistory : AvaloniaObject
{
    private RegionHistory()
    {
    }

    public static readonly AttachedProperty<NavigationRegion?> SourceProperty =
        AvaloniaProperty.RegisterAttached<RegionHistory, ItemsControl, NavigationRegion?>("Source");

    public static readonly AttachedProperty<double> MinPaneWidthProperty =
        AvaloniaProperty.RegisterAttached<RegionHistory, ItemsControl, double>("MinPaneWidth", 320,
            validate: static width => double.IsFinite(width) && width > 0);

    public static readonly AttachedProperty<int> MaxVisiblePanesProperty =
        AvaloniaProperty.RegisterAttached<RegionHistory, ItemsControl, int>("MaxVisiblePanes", 2,
            validate: static count => count > 0);

    static RegionHistory()
    {
        SourceProperty.Changed.AddClassHandler<ItemsControl>(RegionHistoryBinding.Changed);
    }

    public static NavigationRegion? GetSource(ItemsControl host) => host.GetValue(SourceProperty);
    public static void SetSource(ItemsControl host, NavigationRegion? value) => host.SetValue(SourceProperty, value);

    /// <summary>Minimum width of each visible pane, in logical units.</summary>
    public static double GetMinPaneWidth(ItemsControl host) => host.GetValue(MinPaneWidthProperty);

    public static void SetMinPaneWidth(ItemsControl host, double value) => host.SetValue(MinPaneWidthProperty, value);

    /// <summary>Maximum number of panes, including the active page.</summary>
    public static int GetMaxVisiblePanes(ItemsControl host) => host.GetValue(MaxVisiblePanesProperty);

    public static void SetMaxVisiblePanes(ItemsControl host, int value) =>
        host.SetValue(MaxVisiblePanesProperty, value);
}
