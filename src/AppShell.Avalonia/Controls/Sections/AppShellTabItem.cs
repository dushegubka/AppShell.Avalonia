namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Interactivity;
using global::Avalonia.LogicalTree;
using global::Avalonia.Layout;

internal sealed class AppShellTabItem : TabItem
{
    private static readonly DirectProperty<AppShellTabItem, bool> _showLabelProperty =
        AvaloniaProperty.RegisterDirect<AppShellTabItem, bool>(nameof(ShowLabel), tab => tab.ShowLabel);

    private static readonly DirectProperty<AppShellTabItem, Orientation> _headerOrientationProperty =
        AvaloniaProperty.RegisterDirect<AppShellTabItem, Orientation>(nameof(HeaderOrientation),
            tab => tab.HeaderOrientation);

    private bool _showLabel = true;
    private Orientation _headerOrientation;
    private IDisposable? _overflowFocus;

    public bool ShowLabel => _showLabel;
    public Orientation HeaderOrientation => _headerOrientation;

    internal void UpdateLayout(AppShell shell)
    {
        var menu = shell.NavigationMenu;
        PseudoClasses.Set(":bar", menu == NavigationMenu.Bar);
        PseudoClasses.Set(":rail", menu == NavigationMenu.Rail);
        PseudoClasses.Set(":sidebar", menu == NavigationMenu.Sidebar);
        PseudoClasses.Set(":tabs", menu == NavigationMenu.Tabs);
        PseudoClasses.Set(":drawer", menu == NavigationMenu.Drawer);
        var stacked = menu is NavigationMenu.Bar or NavigationMenu.Rail;
        var label = Icon is null || shell.NavigationLabels == NavigationLabels.Always ||
                    shell.NavigationLabels == NavigationLabels.SelectedOnly && IsSelected;
        SetAndRaise(_showLabelProperty, ref _showLabel, label);
        SetAndRaise(_headerOrientationProperty, ref _headerOrientation,
            stacked ? Orientation.Vertical : Orientation.Horizontal);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if ((change.Property == IsSelectedProperty || change.Property == IconProperty) && Parent is AppShell shell)
        {
            UpdateLayout(shell);
        }
    }

    internal bool IsOverflowed => _overflowFocus is not null;

    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        // Once the shell is loaded, a placement change recycles only the header.
        // Leave initial theme resolution and teardown to Avalonia.
        if (Parent is null && Content is ShellSection { Parent: AppShell { IsLoaded: true } } section)
        {
            LogicalChildren.Remove(section);
            // A custom ItemTemplate can also use the section as the header.
            if (ReferenceEquals(Header, section))
            {
                LogicalChildren.Remove(section);
            }
        }

        base.OnDetachedFromLogicalTree(e);
    }

    internal void SetOverflowed(bool value)
    {
        if (value == IsOverflowed)
        {
            return;
        }

        if (value)
        {
            _overflowFocus = SetValue(FocusableProperty, false, BindingPriority.Animation);
        }
        else
        {
            _overflowFocus?.Dispose();
            _overflowFocus = null;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        SetOverflowed(false);
        base.OnDetachedFromVisualTree(e);
    }

    protected override Type StyleKeyOverride => typeof(TabItem);

    protected override AutomationPeer OnCreateAutomationPeer() => new TabItemPeer(this);

    protected override void OnAccessKey(RoutedEventArgs eventArgs)
    {
        if (Parent is not AppShell shell)
        {
            base.OnAccessKey(eventArgs);
            return;
        }

        Focus();
        SelectInShell(shell, this);
        eventArgs.Handled = true;
    }

    internal static void SelectInShell(AppShell shell, Control tab)
    {
        var index = shell.IndexFromContainer(tab);
        if (index >= 0 && index < shell.ItemsView.Count)
        {
            shell.SelectItemCommand.Execute(shell.ItemsView[index]);
        }
    }

    internal string? GetSectionDisplayName()
    {
        var name = AutomationProperties.GetName(this);
        if (Content is not ShellSection section)
        {
            return name;
        }

        return section.Header switch
        {
            string text when string.IsNullOrWhiteSpace(name) || name == text => GetDisplayName(text),
            _ when !string.IsNullOrWhiteSpace(name) => name,
            AccessText { Text: { } text } => GetDisplayName(text),
            TextBlock { Text: { } text } => text,
            Control control => AutomationProperties.GetName(control) ?? section.Id,
            { } value => value.ToString(),
            _ => section.Id
        };
    }

    private static string GetDisplayName(string title)
    {
        // Match AccessText: a single underscore marks the key, two display a literal underscore.
        var index = title.IndexOf('_');
        while (index >= 0 && index < title.Length - 1)
        {
            if (title[index + 1] != '_')
            {
                title = title.Remove(index, 1);
                break;
            }

            index = title.IndexOf('_', index + 2);
        }

        return title.Replace("__", "_", StringComparison.Ordinal);
    }
}
