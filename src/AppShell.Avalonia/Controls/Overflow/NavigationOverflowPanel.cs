namespace AppShell.Avalonia.Controls.Overflow;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls.Sections;

internal sealed class NavigationOverflowPanel : StackPanel
{
    private const string DefaultOverflowLabel = "More";
    private const string ActiveSectionLabel = "{0}, active section: {1}";
    private const string CheckMark = "✓";
    private const string SelectedSectionStatus = "Selected section";

    public static readonly StyledProperty<string> OverflowLabelProperty =
        AvaloniaProperty.Register<NavigationOverflowPanel, string>(nameof(OverflowLabel), DefaultOverflowLabel);

    private readonly MenuFlyout _menu = new();
    private readonly Button _more;
    private readonly List<AppShellTabItem> _menuTabs = [];
    private AppShell? _shell;
    private int _visibleCount;
    private bool _restoreTabFocus;

    public NavigationOverflowPanel()
    {
        ClipToBounds = true;
        _more = new Button
        {
            Name = "PART_OverflowButton",
            Content = OverflowLabel,
            Flyout = _menu,
            IsVisible = false
        };
        // Keep the button outside Children, which belongs to the item container generator.
        LogicalChildren.Add(_more);
        VisualChildren.Add(_more);
        _menu.Opening += (_, _) => UpdateMenuLabels();
    }

    public string OverflowLabel
    {
        get => GetValue(OverflowLabelProperty);
        set => SetValue(OverflowLabelProperty, value);
    }

    internal bool TryDismiss()
    {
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
        _shell = this.FindAncestorOfType<AppShell>();
        if (_shell is not null)
        {
            _shell.PropertyChanged += OnShellPropertyChanged;
            if (_shell.NavigationMenu is not null)
            {
                ApplyLayout(_shell);
            }
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_shell is not null)
        {
            var shell = _shell;
            shell.PropertyChanged -= OnShellPropertyChanged;
            _shell = null;
            if (_restoreTabFocus || _more.IsFocused || _menu.IsOpen)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (shell.IsAttachedToVisualTree())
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
            _more.Content = OverflowLabel;
            UpdateMenuLabels();
        }
    }

    internal void ApplyLayout(AppShell shell)
    {
        var vertical = shell.NavigationMenu == NavigationMenu.Drawer ||
                       shell.TabStripPlacement is Dock.Left or Dock.Right;
        Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;
        Spacing = shell.CurrentLayout?.Spacing ?? 0;
        if (vertical && _more.IsVisible)
        {
            UpdateButton(false, 0);
            foreach (var child in Children)
            {
                if (child is AppShellTabItem tab)
                {
                    tab.SetOverflowed(false);
                }
            }

            UpdateMenuItems();
            UpdateKeyboardTarget();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = base.MeasureOverride(availableSize);
        if (Orientation == Orientation.Vertical)
        {
            return desired;
        }

        UpdateButton(desired.Width > availableSize.Width, availableSize.Height);
        return new Size(Math.Min(desired.Width, availableSize.Width),
            Math.Max(desired.Height, _more.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Orientation == Orientation.Vertical)
        {
            return base.ArrangeOverride(finalSize);
        }

        var totalWidth = 0d;
        foreach (var child in Children)
        {
            if (child.IsVisible)
            {
                totalWidth += child.DesiredSize.Width + Spacing;
            }
        }

        var hasOverflow = totalWidth - Spacing > finalSize.Width;
        UpdateButton(hasOverflow, finalSize.Height);
        var buttonWidth = hasOverflow ? Math.Min(_more.DesiredSize.Width, finalSize.Width) : 0;
        var availableWidth = finalSize.Width - buttonWidth;
        var x = 0d;
        var overflow = false;
        var restoreFocus = false;
        _visibleCount = 0;

        foreach (var child in Children)
        {
            if (!child.IsVisible)
            {
                continue;
            }

            var width = child.DesiredSize.Width;
            overflow |= hasOverflow && x + width > availableWidth;
            if (child is AppShellTabItem tab)
            {
                restoreFocus |= overflow && tab.IsFocused;
                tab.SetOverflowed(overflow);
            }

            // The clipped bounds also mark the native tab peer offscreen.
            child.Arrange(new Rect(overflow ? finalSize.Width : x, 0, width, finalSize.Height));
            if (!overflow)
            {
                x += width + Spacing;
                _visibleCount++;
            }
        }

        if (hasOverflow)
        {
            _more.Arrange(new Rect(availableWidth, 0, buttonWidth, finalSize.Height));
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

    protected override IInputElement? GetControlInDirection(NavigationDirection direction, Control? from)
    {
        if (_more.IsVisible && _visibleCount == 0)
        {
            return ReferenceEquals(from, _more) ? null : _more;
        }

        if (ReferenceEquals(from, _more) &&
            direction is NavigationDirection.Left or NavigationDirection.Previous)
        {
            return Children.LastOrDefault(child =>
                child.IsVisible && child is not AppShellTabItem { IsOverflowed: true });
        }

        var next = base.GetControlInDirection(direction, from);
        if (next is AppShellTabItem { IsOverflowed: true })
        {
            if (direction == NavigationDirection.Last)
            {
                return _more;
            }

            return direction is NavigationDirection.Right or NavigationDirection.Next ? _more : null;
        }

        return next;
    }

    private void UpdateButton(bool show, double height)
    {
        if (_more.IsVisible != show)
        {
            if (!show)
            {
                _restoreTabFocus |= _more.IsFocused || _menu.IsOpen;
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

        var menuIndex = 0;
        foreach (var child in Children)
        {
            if (child is not AppShellTabItem { IsVisible: true, IsOverflowed: true } tab)
            {
                continue;
            }

            var itemIndex = shell.IndexFromContainer(tab);
            if (itemIndex < 0)
            {
                continue;
            }

            var item = shell.ItemsView[itemIndex];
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

    private void OnShellPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == AppShell.SelectedSectionProperty)
        {
            UpdateMenuLabels();
            UpdateKeyboardTarget();
        }
        else if (change.Property == KeyboardNavigation.TabOnceActiveElementProperty)
        {
            UpdateKeyboardTarget();
        }
    }

    private static Control? FindVisibleTab(AppShell shell)
    {
        var selected = shell.ContainerFromIndex(shell.IndexOfSectionItem(shell.ActiveItem));
        return selected is { IsEffectivelyEnabled: true, IsEffectivelyVisible: true, Focusable: true }
            ? selected
            : shell.ItemsPanelRoot?.Children.FirstOrDefault(child =>
                child.IsEffectivelyEnabled && child.IsEffectivelyVisible && child.Focusable);
    }

    private void UpdateKeyboardTarget()
    {
        if (_shell is not { } shell)
        {
            return;
        }

        var selected = shell.ContainerFromIndex(shell.IndexOfSectionItem(shell.ActiveItem));
        var target = _more.IsVisible && (selected is AppShellTabItem { IsOverflowed: true } || _visibleCount == 0)
            ? _more
            : FindVisibleTab(shell);
        if (!ReferenceEquals(KeyboardNavigation.GetTabOnceActiveElement(this), target))
        {
            KeyboardNavigation.SetTabOnceActiveElement(this, target);
        }
    }

    private void UpdateMenuLabels()
    {
        string? activeTitle = null;
        for (var index = 0; index < _menuTabs.Count; index++)
        {
            var tab = _menuTabs[index];
            var menuItem = (MenuItem)_menu.Items[index]!;
            var title = tab.GetSectionDisplayName() ?? string.Empty;
            menuItem.Header = title.Replace("_", "__", StringComparison.Ordinal);
            AutomationProperties.SetName(menuItem, title);
            var isActive = ReferenceEquals(tab.Content, _shell?.SelectedSection);
            AutomationProperties.SetItemStatus(menuItem, isActive ? SelectedSectionStatus : null);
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
            ? OverflowLabel
            : string.Format(System.Globalization.CultureInfo.CurrentCulture, ActiveSectionLabel, OverflowLabel,
                activeTitle));
    }
}
