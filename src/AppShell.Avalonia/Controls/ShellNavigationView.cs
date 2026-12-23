namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using System.Windows.Input;
using Commands;
using Layouts;

/// <summary>A stand-alone section selector with no page stack or session.
/// Use ItemsSource, SelectedItem and ItemTemplate independently of the surrounding shell.</summary>
[TemplatePart(NavigationMenuHost.DockPart, typeof(Decorator), IsRequired = false)]
[TemplatePart(NavigationMenuHost.SurfacePart, typeof(Border), IsRequired = false)]
[TemplatePart(NavigationMenuHost.ScrollPart, typeof(ScrollViewer), IsRequired = false)]
[TemplatePart(NavigationMenuHost.DrawerPart, typeof(DrawerPage), IsRequired = false)]
[TemplatePart(NavigationMenuHost.TogglePart, typeof(Button), IsRequired = false)]
public sealed class ShellNavigationView : TabControl, INavigationMenu
{
    public static readonly StyledProperty<NavigationMenu> MenuProperty =
        AvaloniaProperty.Register<ShellNavigationView, NavigationMenu>(nameof(Menu), NavigationMenu.Tabs,
            coerce: static (view, value) => ((ShellNavigationView)view).CurrentLayout?.Menu ?? value);

    public static readonly StyledProperty<Dock> PlacementProperty =
        AvaloniaProperty.Register<ShellNavigationView, Dock>(nameof(Placement), Dock.Top,
            coerce: static (view, value) => ((ShellNavigationView)view).CurrentLayout?.Placement ?? value);

    public static readonly StyledProperty<NavigationLabels> LabelsProperty =
        AvaloniaProperty.Register<ShellNavigationView, NavigationLabels>(nameof(Labels),
            coerce: static (view, value) => ((ShellNavigationView)view).CurrentLayout?.Labels ?? value);

    public static readonly StyledProperty<bool> IsFloatingProperty =
        AvaloniaProperty.Register<ShellNavigationView, bool>(nameof(IsFloating),
            coerce: static (view, value) => ((ShellNavigationView)view).CurrentLayout?.IsFloating ?? value);

    private LayoutRules<NavigationLayout>? _layouts;
    private NavigationLayout? CurrentLayout => _layouts?.Current;

    /// <summary>Optional presentation rules evaluated against this selector's own width.</summary>
    public AvaloniaList<NavigationLayout> NavigationLayouts =>
        (_layouts ??= new LayoutRules<NavigationLayout>(static rule => rule.MinWidth, UpdateLayoutRule)).Rules;

    /// <summary>The built-in presentation to use when no width rule matches.</summary>
    /// <remarks>This standalone selector displays flat tabs. Section-based presentations such as Tree,
    /// Grid, Launcher, Stepper, DualRail, Accordion, MegaMenu and Radial require AppShell.</remarks>
    public NavigationMenu Menu
    {
        get => GetValue(MenuProperty);
        set => SetValue(MenuProperty, value);
    }

    /// <summary>Edge used for layout within the view.</summary>
    public Dock Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>Label visibility for items with icons.</summary>
    public NavigationLabels Labels
    {
        get => GetValue(LabelsProperty);
        set => SetValue(LabelsProperty, value);
    }

    /// <summary>Use the theme's detached appearance for this menu.</summary>
    public bool IsFloating
    {
        get => GetValue(IsFloatingProperty);
        set => SetValue(IsFloatingProperty, value);
    }

    private readonly MenuSelectionCommand _select;
    private NavigationMenuHost? _host;
    private Dictionary<TabItem, IDisposable>? _templates;
    private bool _changingLayout;

    public ShellNavigationView()
    {
        _select = new MenuSelectionCommand(this);
        Bind(TabStripPlacementProperty, this.GetObservable(PlacementProperty), BindingPriority.Style);
    }

    TabControl INavigationMenu.Control => this;
    NavigationMenuHost? INavigationMenu.Host => _host;
    NavigationLayout? INavigationMenu.CurrentLayout => CurrentLayout;
    NavigationMenu? INavigationMenu.NavigationMenu => Menu;
    NavigationLabels INavigationMenu.NavigationLabels => Labels;
    bool INavigationMenu.IsNavigationFloating => IsFloating;
    bool INavigationMenu.IsNavigationEffectivelyVisible => true;
    int INavigationMenu.CommittedIndex => SelectedIndex;
    ICommand INavigationMenu.SelectItemCommand => _select;

    protected override void PrepareContainerForItemOverride(Control element, object? item, int index)
    {
        base.PrepareContainerForItemOverride(element, item, index);
        if (element is TabItem tab)
        {
            ApplyItemTemplate(tab);
            tab.PropertyChanged -= OnTabChanged;
            tab.PropertyChanged += OnTabChanged;
            StyleTab(tab);
        }
    }

    protected override void ClearContainerForItemOverride(Control element)
    {
        if (element is TabItem tab)
        {
            ReleaseTab(tab);
        }

        base.ClearContainerForItemOverride(element);
    }

    private void ReleaseTab(TabItem tab)
    {
        tab.PropertyChanged -= OnTabChanged;
        if (_templates is not null && _templates.Remove(tab, out var template))
        {
            template.Dispose();
        }

        tab.Classes.Remove("shell-bar");
        tab.Classes.Remove("shell-rail");
        tab.Classes.Remove("shell-sidebar");
        tab.Classes.Remove("shell-tabs");
        tab.Classes.Remove("shell-drawer-item");
        tab.Classes.Remove("shell-icon-only");
    }

    private void ApplyItemTemplate(TabItem tab)
    {
        if (_templates is not null && _templates.Remove(tab, out var previous))
        {
            previous.Dispose();
        }

        // Preserve the framework's original header and its DisplayMemberBinding template.
        if ((_host?.Presenter?.ItemTemplate ?? CurrentLayout?.ItemTemplate) is { } template)
        {
            (_templates ??= [])[tab] = tab.SetValue(HeaderedContentControl.HeaderTemplateProperty, template,
                BindingPriority.Animation)!;
        }
    }

    private void OnTabChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not TabItem tab)
        {
            return;
        }

        // Avalonia skips ClearContainerForItemOverride for items that are their own container.
        if (args.Property == ParentProperty && !ReferenceEquals(tab.Parent, this))
        {
            ReleaseTab(tab);
        }
        else if (args.Property == TabItem.IconProperty || args.Property == TabItem.IsSelectedProperty)
        {
            UpdateLabel(tab);
        }
        else if (args.Property == IsEffectivelyEnabledProperty)
        {
            _select.Invalidate();
        }
    }

    private void StyleTab(TabItem tab)
    {
        tab.Classes.Set("shell-bar", Menu == NavigationMenu.Bar);
        tab.Classes.Set("shell-rail", Menu == NavigationMenu.Rail);
        tab.Classes.Set("shell-sidebar", Menu == NavigationMenu.Sidebar);
        tab.Classes.Set("shell-tabs", Menu == NavigationMenu.Tabs);
        tab.Classes.Set("shell-drawer-item", Menu == NavigationMenu.Drawer);
        UpdateLabel(tab);
    }

    private void UpdateLabel(TabItem tab)
    {
        tab.Classes.Set("shell-icon-only", tab.Icon is not null &&
                                           (Labels == NavigationLabels.Never ||
                                            Labels == NavigationLabels.SelectedOnly && !tab.IsSelected));
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        _host?.Dispose();
        base.OnApplyTemplate(e);
        _host = NavigationMenuHost.Connect(this, e.NameScope);
        _host?.Apply();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _host?.Deactivate();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == TemplateProperty)
        {
            _host?.Dispose();
            _host = null;
        }

        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty)
        {
            UpdateLayoutRule();
        }
        else if (change.Property == SelectedIndexProperty)
        {
            _host?.Dismiss();
        }
        else if (!_changingLayout && (change.Property == MenuProperty || change.Property == LabelsProperty ||
                                      change.Property == IsFloatingProperty ||
                                      change.Property == TabStripPlacementProperty))
        {
            ApplyMenu();
        }
    }

    private void UpdateLayoutRule()
    {
        var previous = CurrentLayout;
        if (_layouts?.Select(Bounds.Width) != true)
        {
            if (Menu is NavigationMenu.Drawer or NavigationMenu.Launcher)
            {
                _host?.UpdateDrawerLength();
            }

            return;
        }

        _changingLayout = true;
        try
        {
            CoerceValue(MenuProperty);
            CoerceValue(LabelsProperty);
            CoerceValue(IsFloatingProperty);
            CoerceValue(PlacementProperty);
        }
        finally
        {
            _changingLayout = false;
        }

        ApplyMenu(!ReferenceEquals(previous?.ItemTemplate, CurrentLayout?.ItemTemplate));
    }

    internal void RefreshItemTemplates()
    {
        if (ItemsPanelRoot is { } panel)
        {
            foreach (var child in panel.Children)
            {
                if (child is TabItem tab)
                {
                    ApplyItemTemplate(tab);
                }
            }
        }
    }

    private void ApplyMenu(bool templateChanged = false)
    {
        _host?.Apply();
        if (ItemsPanelRoot is not { } panel)
        {
            return;
        }

        foreach (var child in panel.Children)
        {
            if (child is TabItem tab)
            {
                if (templateChanged)
                {
                    ApplyItemTemplate(tab);
                }

                StyleTab(tab);
            }
        }
    }
}
