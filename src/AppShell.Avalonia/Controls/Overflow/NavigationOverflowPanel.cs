namespace AppShell.Avalonia.Controls.Overflow;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls.Sections;
using Layouts;
using global::Avalonia.Data;

internal sealed class NavigationOverflowPanel : StackPanel
{
    private const string DefaultOverflowLabel = "More";
    private const string ActiveSectionLabel = "{0}, active section: {1}";
    private const string CheckMark = "✓";

    public static readonly StyledProperty<string> OverflowLabelProperty =
        AvaloniaProperty.Register<NavigationOverflowPanel, string>(nameof(OverflowLabel), DefaultOverflowLabel);

    private readonly MenuFlyout _menu = new();
    private readonly Button _more;
    private readonly List<TabItem> _menuTabs = [];
    private SectionMenu? _groups;
    private Dictionary<Control, IDisposable>? _hidden;
    private INavigationMenu? _shell;
    private int _visibleCount;
    private double _extent;
    private NavigationDistribution _distribution;
    private bool _restoreTabFocus;
    private string? _activeOverflowName;
    private string? _lastOverflowLabel;

    public NavigationOverflowPanel()
    {
        ClipToBounds = true;
        _more = new Button
        {
            Name = "PART_OverflowButton",
            Content = OverflowLabel,
            Flyout = _menu,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsVisible = false
        };
        // Keep the button outside Children, which belongs to the item container generator.
        LogicalChildren.Add(_more);
        VisualChildren.Add(_more);
        _menu.Opening += (_, _) => UpdateMenuLabels();
    }

    internal void UseGroups(SectionMenu groups)
    {
        _groups = groups;
        _more.Flyout = null;
        _more.Click += (_, _) => groups.OpenOverflow(_more, _visibleCount);
    }

    public string OverflowLabel
    {
        get => GetValue(OverflowLabelProperty);
        set => SetValue(OverflowLabelProperty, value);
    }

    private string ButtonLabel => _more.Content is string { Length: > 0 } text ? text : OverflowLabel;

    internal bool TryDismiss()
    {
        if (_groups is not null)
        {
            _groups.Close();
            return false;
        }

        if (!_menu.IsOpen)
        {
            return false;
        }

        _menu.Hide();
        return true;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _shell = this.FindAncestorOfType<TabControl>() as INavigationMenu;
        if (_shell is not null)
        {
            _shell.Control.PropertyChanged += OnShellPropertyChanged;
            ApplyLayout(_shell);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_shell is not null)
        {
            var shell = _shell;
            shell.Control.PropertyChanged -= OnShellPropertyChanged;
            _shell = null;
            // Grouping can replace the panel while reusing the layout's icon.
            if (_more.Content is Control)
            {
                _more.Content = OverflowLabel;
            }

            if (_restoreTabFocus || _more.IsFocused || _menu.IsOpen || _groups?.HasOverflowPopup == true)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (shell.Control.IsAttachedToVisualTree())
                    {
                        FindVisibleTab(shell)?.Focus();
                    }
                }, DispatcherPriority.Loaded);
            }

            _restoreTabFocus = false;
        }

        TryDismiss();
        _menu.Items.Clear();
        _menuTabs.Clear();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OverflowLabelProperty)
        {
            if (_shell?.CurrentLayout?.OverflowButtonContent is null)
            {
                _more.Content = OverflowLabel;
            }

            UpdateMenuLabels();
        }
    }

    internal void ApplyLayout(INavigationMenu shell)
    {
        var presenter = shell.Host?.Presenter;
        var layout = shell.CurrentLayout;
        var theme = presenter?.OverflowButtonTheme ?? layout?.OverflowButtonTheme ??
            shell.Control.FindResource("AppShell.NavigationOverflow") as global::Avalonia.Styling.ControlTheme;
        _more.Classes.Set("shell-bar", theme is null &&
                                       shell.NavigationMenu is NavigationMenu.Bar or NavigationMenu.Dock
                                           or NavigationMenu.Segmented);
        var vertical = shell.NavigationMenu == NavigationMenu.Drawer ||
                       shell.Control.TabStripPlacement is Dock.Left or Dock.Right;
        Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;
        Spacing = presenter?.Spacing ?? shell.CurrentLayout?.Spacing ?? 0;
        var mode = presenter?.Distribution ?? shell.CurrentLayout?.Distribution ?? NavigationDistribution.Auto;
        if (mode == NavigationDistribution.Auto && shell.NavigationMenu == NavigationMenu.Segmented)
        {
            mode = NavigationDistribution.Equal;
        }

        theme ??= shell.Control.FindResource("AppShell.NavigationButton") as global::Avalonia.Styling.ControlTheme;
        if (theme is not null)
        {
            if (!ReferenceEquals(_more.Theme, theme))
            {
                _more.Theme = theme;
            }
        }
        else if (_more.IsSet(ThemeProperty))
        {
            _more.ClearValue(ThemeProperty);
        }

        if (_shell is not null)
        {
            ApplyButtonContent(layout);
        }

        if (_groups is null && !ReferenceEquals(_menu.FlyoutPresenterTheme, presenter?.OverflowMenuTheme))
        {
            _menu.FlyoutPresenterTheme = presenter?.OverflowMenuTheme;
        }

        if (_distribution != mode)
        {
            _distribution = mode;
            InvalidateMeasure();
        }

        if (vertical && _more.IsVisible)
        {
            UpdateButton(false, 0);
            foreach (var child in Children)
            {
                if (child is TabItem || _groups is not null)
                {
                    SetOverflowed(child, false);
                }
            }

            UpdateMenuItems();
            UpdateKeyboardTarget();
        }
    }

    private void ApplyButtonContent(NavigationLayout? layout)
    {
        if (layout?.OverflowButtonContentTemplate is { } template)
        {
            _more.ContentTemplate = template;
        }
        else if (_more.IsSet(ContentControl.ContentTemplateProperty))
        {
            _more.ClearValue(ContentControl.ContentTemplateProperty);
        }

        _more.Content = layout?.OverflowButtonContent ?? OverflowLabel;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = base.MeasureOverride(availableSize);
        if (Orientation == Orientation.Vertical)
        {
            return desired;
        }

        _extent = _distribution == NavigationDistribution.Equal
            ? NavigationSlots.EqualExtent(Children, Spacing)
            : desired.Width;
        UpdateButton(_extent > availableSize.Width, availableSize.Height);
        return new Size(Math.Min(_extent, availableSize.Width),
            Math.Max(desired.Height, _more.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Orientation == Orientation.Vertical)
        {
            return base.ArrangeOverride(finalSize);
        }

        var hasOverflow = _extent > finalSize.Width;
        UpdateButton(hasOverflow, finalSize.Height);
        var buttonWidth = hasOverflow ? Math.Min(_more.DesiredSize.Width, finalSize.Width) : 0;
        var slots = NavigationSlots.Arrange(Children, finalSize.Width, Spacing, _distribution,
            hasOverflow ? buttonWidth : null);
        var x = slots.Inset;
        var restoreFocus = false;
        var previousCount = _visibleCount;
        _visibleCount = 0;

        foreach (var child in Children)
        {
            if (!child.IsVisible)
            {
                continue;
            }

            var overflow = _visibleCount >= slots.Visible;
            var width = overflow ? child.DesiredSize.Width : slots.EqualWidth ?? child.DesiredSize.Width;
            if (child is TabItem || _groups is not null)
            {
                restoreFocus |= overflow && child.IsFocused;
                SetOverflowed(child, overflow);
            }

            // The clipped bounds also mark the native tab peer offscreen.
            child.Arrange(new Rect(overflow ? finalSize.Width : x, 0, width, finalSize.Height));
            if (!overflow)
            {
                x += width + slots.Gap;
                _visibleCount++;
            }
        }

        if (previousCount != _visibleCount && _groups is { IsOpen: true })
        {
            _groups.Close();
            restoreFocus = hasOverflow;
        }

        if (hasOverflow)
        {
            buttonWidth = slots.EqualWidth ?? buttonWidth;
            var left = _distribution == NavigationDistribution.Compact
                ? x
                : finalSize.Width - slots.Inset - buttonWidth;
            _more.Arrange(new Rect(left, 0, buttonWidth, finalSize.Height));
        }

        UpdateMenuItems();
        UpdateKeyboardTarget();
        if (_restoreTabFocus && !hasOverflow)
        {
            _restoreTabFocus = false;
            if (_shell is { } shell)
            {
                FindVisibleTab(shell)?.Focus();
            }
        }

        if (restoreFocus)
        {
            _more.Focus();
        }

        return finalSize;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_groups is null || e.Handled || e.KeyModifiers != KeyModifiers.None ||
            e.Source is not Button button)
        {
            return;
        }

        var horizontal = Orientation == Orientation.Horizontal;
        var direction = e.Key switch
        {
            Key.Right when horizontal => NavigationDirection.Right,
            Key.Left when horizontal => NavigationDirection.Left,
            Key.Up when !horizontal => NavigationDirection.Up,
            Key.Down when !horizontal => NavigationDirection.Down,
            Key.Home => NavigationDirection.First,
            Key.End => NavigationDirection.Last,
            _ => (NavigationDirection?)null
        };
        if (direction is not { } movement)
        {
            return;
        }

        e.Handled = true;
        var next = GetControlInDirection(movement, button);
        if (next is Button target && target.Focus(NavigationMethod.Directional) &&
            target.DataContext is NavigationNode { Section: not null, IsActive: false } node)
        {
            _shell?.SelectItemCommand.Execute(node.Item);
        }
    }

    protected override IInputElement? GetControlInDirection(NavigationDirection direction, Control? from)
    {
        if (_more.IsVisible && _visibleCount == 0)
        {
            return ReferenceEquals(from, _more) ? null : _more;
        }

        if (ReferenceEquals(from, _more) &&
            direction is NavigationDirection.Left or NavigationDirection.Previous)
        {
            return Children.LastOrDefault(static child =>
                child.IsEffectivelyEnabled && child.IsEffectivelyVisible && child.Focusable);
        }

        var next = base.GetControlInDirection(direction, from);
        if (IsOverflowed(next))
        {
            if (direction == NavigationDirection.Last)
            {
                return _more;
            }

            return direction is NavigationDirection.Right or NavigationDirection.Next ? _more : null;
        }

        return next;
    }

    private bool IsOverflowed(IInputElement? control) => control is Control tab && _hidden?.ContainsKey(tab) == true;

    private void SetOverflowed(Control tab, bool hidden)
    {
        if (hidden)
        {
            _hidden ??= [];
            if (!_hidden.ContainsKey(tab))
            {
                _hidden.Add(tab, tab.SetValue(FocusableProperty, false, BindingPriority.Animation)!);
                tab.DetachedFromVisualTree += OnTabDetached;
            }
        }
        else if (_hidden is not null && _hidden.Remove(tab, out var previous))
        {
            tab.DetachedFromVisualTree -= OnTabDetached;
            previous.Dispose();
        }
    }

    private void OnTabDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is Control tab)
        {
            SetOverflowed(tab, false);
        }
    }

    private void UpdateButton(bool show, double height)
    {
        if (_more.IsVisible != show)
        {
            if (!show)
            {
                _restoreTabFocus |= _more.IsFocused || _menu.IsOpen || _groups?.HasOverflowPopup == true;
                TryDismiss();
            }

            _more.IsVisible = show;
        }

        if (show)
        {
            _more.Measure(new Size(double.PositiveInfinity, height));
        }
    }

    private void UpdateMenuItems()
    {
        if (_shell is not { } shell)
        {
            return;
        }

        if (_groups is not null)
        {
            RefreshGroupSelection();
            return;
        }

        var menuIndex = 0;
        foreach (var child in Children)
        {
            if (child is not TabItem { IsVisible: true } tab || !IsOverflowed(tab))
            {
                continue;
            }

            var itemIndex = shell.Control.IndexFromContainer(tab);
            if (itemIndex < 0)
            {
                continue;
            }

            var item = shell is ShellNavigationView ? tab : shell.Control.ItemsView[itemIndex];
            if (menuIndex == _menuTabs.Count)
            {
                _menuTabs.Add(tab);
                _menu.Items.Add(new MenuItem { Command = shell.SelectItemCommand, CommandParameter = item });
            }
            else if (!ReferenceEquals(_menuTabs[menuIndex], tab) ||
                     !ReferenceEquals(((MenuItem)_menu.Items[menuIndex]!).CommandParameter, item))
            {
                _menuTabs[menuIndex] = tab;
                _menu.Items[menuIndex] = new MenuItem { Command = shell.SelectItemCommand, CommandParameter = item };
            }

            menuIndex++;
        }

        while (_menuTabs.Count > menuIndex)
        {
            _menuTabs.RemoveAt(_menuTabs.Count - 1);
            _menu.Items.RemoveAt(_menu.Items.Count - 1);
        }

        if (menuIndex == 0)
        {
            TryDismiss();
        }

        UpdateMenuLabels();
    }

    internal void RefreshGroupSelection()
    {
        if (!_more.IsVisible)
        {
            return;
        }

        Control? active = null;
        for (var i = _visibleCount; i < Children.Count; i++)
        {
            if (Children[i].DataContext is NavigationNode { IsActive: true })
            {
                active = Children[i];
                break;
            }
        }

        _more.Classes.Set("active-section", active is not null);
        var name = active is null ? null : AutomationProperties.GetName(active);
        if (_activeOverflowName != name || _lastOverflowLabel != ButtonLabel)
        {
            _activeOverflowName = name;
            _lastOverflowLabel = ButtonLabel;
            AutomationProperties.SetName(_more,
                name is null
                    ? ButtonLabel
                    : string.Format(System.Globalization.CultureInfo.CurrentCulture, ActiveSectionLabel, ButtonLabel,
                        name));
        }
    }

    private void OnShellPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == AppShell.SelectedSectionProperty ||
            sender is ShellNavigationView && change.Property == SelectingItemsControl.SelectedIndexProperty)
        {
            UpdateMenuLabels();
            UpdateKeyboardTarget();
        }
        else if (change.Property == TabControl.TabStripPlacementProperty && _shell is { NavigationMenu: null } shell)
        {
            ApplyLayout(shell);
        }
        else if (change.Property == KeyboardNavigation.TabOnceActiveElementProperty)
        {
            UpdateKeyboardTarget();
        }
    }

    private static Control? FindVisibleTab(INavigationMenu shell)
    {
        if (shell.Control is AppShell { UsesGroupedMenu: true } owner)
        {
            return SectionMenu.FocusTarget(owner);
        }

        var selected = shell.Control.ContainerFromIndex(shell.CommittedIndex);
        return selected is { IsEffectivelyEnabled: true, IsEffectivelyVisible: true, Focusable: true }
            ? selected
            : shell.Control.ItemsPanelRoot?.Children.FirstOrDefault(child =>
                child.IsEffectivelyEnabled && child.IsEffectivelyVisible && child.Focusable);
    }

    private void UpdateKeyboardTarget()
    {
        if (_groups is not null)
        {
            return;
        }

        if (_shell is not { } shell)
        {
            return;
        }

        var selected = shell.Control.ContainerFromIndex(shell.CommittedIndex);
        var target = _more.IsVisible && (IsOverflowed(selected) || _visibleCount == 0)
            ? _more
            : FindVisibleTab(shell);
        if (!ReferenceEquals(KeyboardNavigation.GetTabOnceActiveElement(this), target))
        {
            KeyboardNavigation.SetTabOnceActiveElement(this, target);
        }
    }

    private void UpdateMenuLabels()
    {
        if (_groups is not null)
        {
            RefreshGroupSelection();
            return;
        }

        string? activeTitle = null;
        var active = _menuTabs.Count > 0 && _shell is { } menu
            ? menu.Control.ContainerFromIndex(menu.CommittedIndex)
            : null;
        for (var index = 0; index < _menuTabs.Count; index++)
        {
            var tab = _menuTabs[index];
            var menuItem = (MenuItem)_menu.Items[index]!;
            var title = tab is AppShellTabItem section
                ? section.GetSectionDisplayName() ?? string.Empty
                : AutomationProperties.GetName(tab) ?? tab.Header?.ToString() ?? string.Empty;
            var template = _shell is ShellNavigationView ? tab.HeaderTemplate : null;
            menuItem.HeaderTemplate = template;
            menuItem.Header = template is null ? title.Replace("_", "__", StringComparison.Ordinal) : tab.Header;
            AutomationProperties.SetName(menuItem, title);
            var isActive = ReferenceEquals(tab, active);
            AutomationProperties.SetItemStatus(menuItem, isActive ? NavigationRow.ActiveSection : null);
            if (isActive)
            {
                activeTitle = title;
                menuItem.Icon ??= new TextBlock { Text = CheckMark };
            }
            else if (menuItem.Icon is not null)
            {
                menuItem.Icon = null;
            }
        }

        _more.Classes.Set("active-section", activeTitle is not null);
        AutomationProperties.SetName(_more, activeTitle is null
            ? ButtonLabel
            : string.Format(System.Globalization.CultureInfo.CurrentCulture, ActiveSectionLabel, ButtonLabel,
                activeTitle));
    }
}
