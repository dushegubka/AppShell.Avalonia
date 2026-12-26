namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Layout;
using global::Avalonia.Styling;

/// <summary>One width range of a shell. Replace an entry to reconfigure a running shell.</summary>
public sealed class NavigationLayout
{
    /// <summary>Inclusive lower bound in device-independent units. Defaults to zero.</summary>
    public double MinWidth
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            field = value;
        }
    }

    /// <summary>Default edge when TabStripPlacement is not set by the application.</summary>
    public Dock Placement { get; init; } = Dock.Bottom;

    /// <summary>Presentation used for this width range.</summary>
    public NavigationMenu Menu { get; init; } = NavigationMenu.Bar;

    /// <summary>Labels for sections that have icons.</summary>
    public NavigationLabels Labels { get; init; }

    /// <summary>Whether to use a detached navigation surface.</summary>
    public bool IsFloating { get; init; }

    /// <summary>Requested width. NaN uses the built-in size or the supplied surface theme.</summary>
    public double Width
    {
        get;
        init => field = Dimension(value, nameof(Width));
    } = double.NaN;

    /// <summary>Width of the expanded side rail. NaN uses the sidebar width defined by the theme.</summary>
    public double ExpandedWidth
    {
        get;
        init => field = Dimension(value, nameof(ExpandedWidth));
    } = double.NaN;

    /// <summary>Show the built-in expand and collapse button for a left or right AppShell rail.</summary>
    public bool ShowExpandButton { get; init; }

    /// <summary>Inline resizes the content. Overlay keeps its width. Both retain the compact strip when closed.</summary>
    /// <remarks>The corresponding compact SplitView modes are also accepted.</remarks>
    public SplitViewDisplayMode ExpansionMode { get; init; } = SplitViewDisplayMode.Inline;

    /// <summary>Requested height. NaN uses the built-in size or the supplied surface theme.</summary>
    public double Height
    {
        get;
        init => field = Dimension(value, nameof(Height));
    } = double.NaN;

    /// <summary>Space around the menu surface. Null keeps the theme value.</summary>
    public Thickness? Margin { get; init; }

    /// <summary>Space inside the menu surface.</summary>
    public Thickness? Padding { get; init; }

    /// <summary>Corner radii of the menu surface.</summary>
    public CornerRadius? CornerRadius { get; init; }

    /// <summary>Space between adjacent items in the menu.</summary>
    public double? Spacing { get; init; }

    /// <summary>Horizontal item distribution. Vertical menus keep their scrolling layout.</summary>
    public NavigationDistribution Distribution { get; init; }

    /// <summary>Alignment within the space reserved for the menu.</summary>
    public HorizontalAlignment? HorizontalAlignment { get; init; }

    /// <summary>Alignment within the space reserved for the menu.</summary>
    public VerticalAlignment? VerticalAlignment { get; init; }

    /// <summary>How to present section groups. Auto follows the menu kind.</summary>
    public GroupDisplay GroupDisplay { get; init; }

    /// <summary>Optional header template for SectionGroup in this width range.</summary>
    public IDataTemplate? GroupTemplate { get; init; }

    /// <summary>Optional header template for ShellNavigationItem.</summary>
    public IDataTemplate? ItemTemplate { get; init; }

    /// <summary>Content of the More button, such as text or a PathIcon. Null uses AppShell.NavigationOverflowLabel.</summary>
    /// <remarks>Use a content template to create separate visuals when sharing a layout across controls.</remarks>
    public object? OverflowButtonContent { get; init; }

    /// <summary>Displays the More button content or, when omitted, the localized label.</summary>
    public IDataTemplate? OverflowButtonContentTemplate { get; init; }

    /// <summary>Optional theme targeting Button. A NavigationItemsPresenter can override it for its own menu.</summary>
    public ControlTheme? OverflowButtonTheme { get; init; }

    /// <summary>Replaces the menu contents while the host retains placement, Rail and Drawer behavior.</summary>
    /// <remarks>
    /// The template receives the owning <see cref="AppShell"/> or <see cref="ShellNavigationView"/>
    /// as its data context. Reusing the same template instance across adjacent layouts preserves the
    /// menu control. A different template replaces only that control, not the current page or its stack.
    /// Place a <see cref="NavigationItemsPresenter"/> in the template for built-in selection,
    /// grouping and overflow inside your own layout. For fully custom items use
    /// <see cref="AppShell.SelectItemCommand"/> with the original item on AppShell, or bind SelectedItem
    /// on ShellNavigationView. Without a presenter the template owns item layout and overflow.
    /// </remarks>
    public IDataTemplate? MenuTemplate { get; init; }

    /// <summary>Optional theme for the navigation surface (Border).</summary>
    public ControlTheme? Theme { get; init; }

    private static double Dimension(double value, string name)
    {
        if (value < 0 || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name, value, null);
        }

        return value;
    }
}
