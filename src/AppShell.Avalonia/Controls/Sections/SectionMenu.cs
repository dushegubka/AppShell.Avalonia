namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using Overflow;

/// <summary>Builds only menu headers. Selection and pages remain owned by AppShell.</summary>
internal sealed class SectionMenu
{
    private readonly AppShell _shell;
    private readonly GroupDisplay _display;
    private readonly SectionPopup _popup;

    internal SectionMenu(AppShell shell, GroupDisplay display)
    {
        _shell = shell;
        _display = display;
        _popup = new SectionPopup(shell, this);
    }

    internal bool IsOpen => _popup.IsOpen;
    internal bool HasOverflowPopup => _popup.IsOverflow;
    internal bool Back() => _popup.Back();
    internal void Close() => _popup.Close();

    internal Control Build()
    {
        if (_display == GroupDisplay.Inline)
        {
            return Tree(_shell.NavigationTree);
        }

        var template = _shell.FindResource("AppShell.NavigationOverflowPanelTemplate") as ITemplate<Panel>;
        var panel = template?.Build() as NavigationOverflowPanel ?? new NavigationOverflowPanel();
        panel.UseGroups(this);
        foreach (var node in _shell.NavigationTree)
        {
            panel.Children.Add(Row(node, false));
        }

        panel.ApplyLayout(_shell);
        return panel;
    }

    internal void OpenOverflow(Button anchor, int first)
    {
        _popup.Open(anchor, null, _display == GroupDisplay.DrillDown, first);
    }

    internal Button Row(NavigationNode node, bool nested, bool showIcon = true)
    {
        var list = nested || _shell.NavigationMenu is NavigationMenu.Sidebar or NavigationMenu.Drawer;
        var button = new NavigationRow(_shell, node, list, showIcon).Button;
        button.Click += OnClick;
        return button;
    }

    private void OnClick(object? sender, RoutedEventArgs args)
    {
        if (sender is not Button { DataContext: NavigationNode { IsEnabled: true } node } anchor)
        {
            return;
        }

        args.Handled = true;
        if (node.Group is null)
        {
            if (node.IsActive && node.Item is { } item)
            {
                _ = ReselectAsync(anchor, item);
            }
            else
            {
                _shell.SelectItemCommand.Execute(node.Item);
            }

            return;
        }

        if (anchor.FindAncestorOfType<TreeViewItem>() is not null)
        {
            node.IsExpanded = !node.IsExpanded;
        }
        else if (_popup.IsOpen)
        {
            _popup.Enter(node);
        }
        else
        {
            _popup.Open(anchor, node, _display == GroupDisplay.DrillDown);
        }
    }

    private async Task ReselectAsync(Button anchor, object item)
    {
        try
        {
            if (_shell.AttachedSession is { } session &&
                await session.SelectItemAsync(item, reselect: true) == NavigationResult.Completed &&
                anchor.IsAttachedToVisualTree())
            {
                Close();
                _shell.DismissNavigationDrawer();
            }
        }
        catch (Exception error)
        {
            _shell.ReportNavigationFailure(error);
        }
    }

    internal TreeView Tree(IEnumerable<NavigationNode> nodes, bool overflow = false)
    {
        var tree = new TreeView
        {
            Theme = _shell.FindResource("AppShell.NavigationTree") as ControlTheme,
            Focusable = false,
            AutoScrollToSelectedItem = false
        };
        tree.AddHandler(InputElement.KeyDownEvent, OnTreeKeyDown, RoutingStrategies.Tunnel);
        foreach (var node in nodes)
        {
            tree.Items.Add(Branch(node, !overflow));
        }

        return tree;
    }

    internal static Button? FocusTarget(Visual root, NavigationNode? preferred = null)
    {
        Button? first = null;
        Button? active = null;
        Button? ancestor = null;
        foreach (var visual in root.GetVisualDescendants())
        {
            if (visual is not Button
                {
                    DataContext: NavigationNode node, IsEffectivelyEnabled: true,
                    IsEffectivelyVisible: true, Focusable: true
                } row)
            {
                continue;
            }

            first ??= row;
            if (node.IsActive)
            {
                active = row;
            }

            if (preferred is null)
            {
                continue;
            }

            if (preferred.Section == node.Section && preferred.Group == node.Group)
            {
                return row;
            }

            for (var parent = preferred.Parent; parent is not null; parent = parent.Parent)
            {
                if (parent.Group == node.Group)
                {
                    ancestor = row;
                    break;
                }
            }
        }

        return ancestor ?? active ?? first;
    }

    private static void OnTreeKeyDown(object? sender, KeyEventArgs args)
    {
        if (sender is not TreeView tree || args.KeyModifiers != KeyModifiers.None ||
            args.Source is not Button { DataContext: NavigationNode node } current ||
            args.Key is not (Key.Right or Key.Left or Key.Up or Key.Down))
        {
            return;
        }

        args.Handled = true;
        if (node.Group is not null && (args.Key == Key.Right || args.Key == Key.Left && node.IsExpanded))
        {
            node.IsExpanded = args.Key == Key.Right;
            return;
        }

        Button? previous = null;
        foreach (var row in tree.GetVisualDescendants().OfType<Button>())
        {
            if (row.DataContext is not NavigationNode target || !row.IsEffectivelyEnabled || !row.IsEffectivelyVisible)
            {
                continue;
            }

            if (args.Key == Key.Up && row == current)
            {
                previous?.Focus(NavigationMethod.Directional);
                return;
            }

            if (args.Key == Key.Down && previous == current || args.Key == Key.Left && target == node.Parent)
            {
                row.Focus(NavigationMethod.Directional);
                return;
            }

            previous = row;
        }
    }

    private TreeViewItem Branch(NavigationNode node, bool showIcon)
    {
        var header = Row(node, true, showIcon);
        header.Classes.Add("inline");
        var item = new TreeViewItem
        {
            DataContext = node,
            Focusable = false,
            Theme = _shell.FindResource("AppShell.NavigationTreeItem") as ControlTheme,
            Header = header
        };
        if (node.Group is not null)
        {
            item.AttachedToVisualTree += OnBranchAttached;
            item.PropertyChanged += OnExpanded;
        }

        return item;
    }

    private void OnBranchAttached(object? sender, VisualTreeAttachmentEventArgs e) =>
        UpdateBranch((TreeViewItem)sender!);

    private void OnExpanded(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TreeViewItem.IsExpandedProperty && sender is TreeViewItem item &&
            item.IsAttachedToVisualTree())
        {
            UpdateBranch(item);
        }
    }

    private void UpdateBranch(TreeViewItem item)
    {
        if (!item.IsExpanded)
        {
            item.Items.Clear();
        }
        else if (item.Items.Count == 0)
        {
            foreach (var child in ((NavigationNode)item.DataContext!).Children)
            {
                item.Items.Add(Branch(child, true));
            }
        }
    }
}
