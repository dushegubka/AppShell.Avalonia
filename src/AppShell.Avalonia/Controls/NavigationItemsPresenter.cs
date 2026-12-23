namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using Layouts;

/// <summary>Places the shell's built-in section items inside a custom NavigationLayout.MenuTemplate.</summary>
/// <remarks>Use one presenter per menu. Give it a finite width to enable horizontal overflow.
/// Its child belongs to the navigation host. No ItemsSource or selection binding is required.</remarks>
public sealed class NavigationItemsPresenter : Decorator
{
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<NavigationItemsPresenter, IDataTemplate?>(nameof(ItemTemplate));

    public static readonly StyledProperty<double?> SpacingProperty =
        AvaloniaProperty.Register<NavigationItemsPresenter, double?>(nameof(Spacing),
            validate: value => value is null || double.IsFinite(value.Value) && value >= 0);

    public static readonly StyledProperty<NavigationDistribution?> DistributionProperty =
        AvaloniaProperty.Register<NavigationItemsPresenter, NavigationDistribution?>(nameof(Distribution));

    public static readonly StyledProperty<ControlTheme?> OverflowButtonThemeProperty =
        AvaloniaProperty.Register<NavigationItemsPresenter, ControlTheme?>(nameof(OverflowButtonTheme));

    public static readonly StyledProperty<ControlTheme?> OverflowMenuThemeProperty =
        AvaloniaProperty.Register<NavigationItemsPresenter, ControlTheme?>(nameof(OverflowMenuTheme));

    private NavigationMenuHost? _host;

    /// <summary>Overrides the layout's item template. AppShell passes a ShellNavigationItem.</summary>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>Minimum space between items in DIP. Null inherits the layout setting.</summary>
    public double? Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>Distribution of horizontal items. Null inherits the layout setting.</summary>
    public NavigationDistribution? Distribution
    {
        get => GetValue(DistributionProperty);
        set => SetValue(DistributionProperty, value);
    }

    /// <summary>Optional theme for the More button.</summary>
    public ControlTheme? OverflowButtonTheme
    {
        get => GetValue(OverflowButtonThemeProperty);
        set => SetValue(OverflowButtonThemeProperty, value);
    }

    /// <summary>Theme for the overflow popup. Target MenuFlyoutPresenter for flat menus and FlyoutPresenter for groups.</summary>
    public ControlTheme? OverflowMenuTheme
    {
        get => GetValue(OverflowMenuThemeProperty);
        set => SetValue(OverflowMenuThemeProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        var host = this.GetVisualAncestors().OfType<INavigationMenu>().FirstOrDefault()?.Host;
        if (host is not null && host.AttachPresenter(this))
        {
            _host = host;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _host?.DetachPresenter(this);
        _host = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_host is not null && (change.Property == ItemTemplateProperty || change.Property == SpacingProperty ||
                                  change.Property == DistributionProperty ||
                                  change.Property == OverflowButtonThemeProperty ||
                                  change.Property == OverflowMenuThemeProperty))
        {
            _host.RefreshPresenter(change.Property == ItemTemplateProperty);
        }
    }
}
