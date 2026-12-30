namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Layout;
using global::Avalonia.Styling;

/// <summary>Alternative arrangements of the same section rows and selection command.</summary>
internal sealed class SectionPanels
{
    private const string SectionsLabel = "Sections";
    internal const string CloseLabel = "Close";
    private const string SearchLabel = "Find a section";
    private readonly AppShell _shell;
    private readonly SectionMenu _menu;
    private readonly SectionPopup _popup;
    private ContentControl? _branch;
    private NavigationNode? _current;
    private StackPanel? _roots;
    internal TextBox? Search { get; private set; }

    internal SectionPanels(AppShell shell, SectionMenu menu, SectionPopup popup)
    {
        _shell = shell;
        _menu = menu;
        _popup = popup;
    }

    internal Control Build(NavigationMenu kind)
    {
        switch (kind)
        {
            case NavigationMenu.Grid:
            case NavigationMenu.Launcher:
                return Tiles(kind == NavigationMenu.Launcher);
            case NavigationMenu.DualRail:
                return Rails();
            default:
                var button = RadialButton();
                button.Theme = _shell.FindResource("AppShell.NavigationRadialButton") as ControlTheme;
                button.HorizontalAlignment = HorizontalAlignment.Center;
                return button;
        }
    }

    private Button RadialButton()
    {
        var open = new Button
        {
            Name = "PART_MenuLauncher",
            Content = _shell.FindResource("AppShell.SectionsLabel") as string ?? SectionsLabel,
            MinHeight = 48
        };
        open.Click += (_, _) => _popup.Open(open, null, true);
        return open;
    }

    private Control Tiles(bool launcher)
    {
        var panel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var node in _menu.Items)
        {
            var tile = _menu.Row(node, false);
            tile.Width = launcher ? 116 : 136;
            tile.MinHeight = launcher ? 96 : 84;
            tile.Margin = new Thickness(4);
            panel.Children.Add(tile);
        }

        if (!launcher)
        {
            return panel;
        }

        var label = _shell.FindResource("AppShell.NavigationSearchLabel") as string ?? SearchLabel;
        var search = Search = new TextBox
        {
            Theme = _shell.FindResource("AppShell.NavigationSearch") as ControlTheme,
            PlaceholderText = label,
            MinHeight = 48,
            CornerRadius = new CornerRadius(24)
        };
        AutomationProperties.SetName(search, label);
        string? query = null;

        void ApplyFilter(Control tile)
        {
            tile.IsVisible = string.IsNullOrEmpty(query) ||
                             AutomationProperties.GetName(tile)?.Contains(query,
                                 StringComparison.CurrentCultureIgnoreCase) == true;
        }

        EventHandler<AvaloniaPropertyChangedEventArgs> onTileChanged = (sender, change) =>
        {
            if (change.Property == AutomationProperties.NameProperty && !string.IsNullOrEmpty(query) &&
                sender is Control tile)
            {
                ApplyFilter(tile);
            }
        };

        foreach (var tile in panel.Children)
        {
            tile.PropertyChanged += onTileChanged;
        }

        search.TextChanged += (_, _) =>
        {
            query = search.Text?.Trim();
            foreach (var tile in panel.Children)
            {
                ApplyFilter(tile);
            }
        };
        var close = new Button
        {
            Theme = _shell.FindResource("AppShell.NavigationButton") as ControlTheme,
            Content = _shell.FindResource("AppShell.CloseMenuLabel") as string ?? CloseLabel,
            Margin = new Thickness(10, 0, 0, 0), MinHeight = 48
        };
        close.Click += (_, _) => _shell.Menu.Host?.Dismiss();
        DockPanel.SetDock(close, Dock.Right);
        var header = new DockPanel { MaxWidth = 540, Children = { close, search } };
        return new StackPanel
        {
            Spacing = 24, Margin = new Thickness(12, 24), MaxWidth = 768, Children = { header, panel }
        };
    }

    internal void ClearFilter() => Search?.Clear();

    private Control Rails()
    {
        var roots = _roots = new StackPanel { Spacing = 4, Width = 68 };
        foreach (var node in _menu.Items)
        {
            roots.Children.Add(_menu.Row(node, false));
        }

        if (!_menu.Items.Any(node => node.Group is not null))
        {
            return roots;
        }

        _branch = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top,
            Margin = new Thickness(6, 0)
        };
        var panel = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(roots, _shell.TabStripPlacement == Dock.Right ? Dock.Right : Dock.Left);
        panel.Children.Add(roots);
        panel.Children.Add(new Border
        {
            Theme = _shell.FindResource("AppShell.NavigationBranch") as ControlTheme,
            Child = _branch
        });
        UpdateSelection();
        return panel;
    }

    internal bool OpenBranch(NavigationNode node)
    {
        if (_branch is null || _roots is null)
        {
            return false;
        }

        if (!ReferenceEquals(node, _current))
        {
            _current = node;
            var root = _roots.Children.First(item => ReferenceEquals(item.DataContext, node));
            var title = new TextBlock
            {
                FontWeight = global::Avalonia.Media.FontWeight.SemiBold,
                TextWrapping = global::Avalonia.Media.TextWrapping.Wrap,
                FontSize = 16, Margin = new Thickness(10, 12)
            };
            // The root owns the original header visual. Use its accessible label in the second column.
            BindWhileAttached(title, TextBlock.TextProperty, root.GetObservable(AutomationProperties.NameProperty));
            _branch.Content = new StackPanel { Spacing = 4, Children = { title, _menu.Tree(node.Children) } };
        }

        return true;
    }

    internal void UpdateSelection()
    {
        if (_branch is not null)
        {
            var branch = _menu.Items.FirstOrDefault(n => n.IsActive && n.Group is not null)
                         ?? _menu.Items.FirstOrDefault(n => n.Group is not null);
            if (branch is not null)
            {
                OpenBranch(branch);
            }
        }
    }

    private static ContentPresenter Heading(SectionGroup group)
    {
        var heading = new ContentPresenter
        {
            FontWeight = global::Avalonia.Media.FontWeight.Bold,
            Margin = new Thickness(10, 8)
        };
        BindWhileAttached(heading, ContentPresenter.ContentProperty, group.GetObservable(SectionGroup.HeaderProperty));
        return heading;
    }

    private static void BindWhileAttached<T>(Control target, StyledProperty<T> property, IObservable<T> source)
    {
        IDisposable? binding = null;
        target.AttachedToVisualTree += (_, _) => binding = target.Bind(property, source);
        target.DetachedFromVisualTree += (_, _) =>
        {
            binding?.Dispose();
            binding = null;
            target.ClearValue(property);
        };
    }

    internal static Control Columns(SectionMenu menu, IEnumerable<NavigationNode> nodes, double width)
    {
        var panel = new WrapPanel();
        var columns = Math.Clamp((int)(width / 190), 1, 4);
        foreach (var node in nodes)
        {
            var item = node.Group is null
                ? (Control)menu.Row(node, true)
                : new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        Heading(node.Group),
                        menu.Tree(node.Children)
                    }
                };
            item.Width = Math.Max(1, Math.Floor((width - 16) / columns));
            item.VerticalAlignment = VerticalAlignment.Top;
            panel.Children.Add(item);
        }

        return panel;
    }

    internal static Canvas? Circle(SectionMenu menu, IReadOnlyList<NavigationNode> entries, double width, double height,
        Button center)
    {
        const double Size = 72;
        // Keep square pointer targets apart even on the diagonals.
        var radius = Math.Max(88, (Size + 2) * Math.Sqrt(2) / (2 * Math.Sin(Math.PI / Math.Max(3, entries.Count))));
        var diameter = radius * 2 + Size;
        if (diameter > width || diameter > height)
        {
            return null;
        }

        var circle = new Canvas
            { Width = diameter, Height = diameter, HorizontalAlignment = HorizontalAlignment.Center };
        center.Width = center.Height = 64;
        center.CornerRadius = new CornerRadius(32);
        Canvas.SetLeft(center, (diameter - center.Width) / 2);
        Canvas.SetTop(center, (diameter - center.Height) / 2);
        circle.Children.Add(center);
        for (var index = 0; index < entries.Count; index++)
        {
            var angle = index * Math.Tau / entries.Count;
            var row = menu.Row(entries[index], false);
            row.Width = row.Height = Size;
            row.CornerRadius = new CornerRadius(Size / 2);
            Canvas.SetLeft(row, radius * (1 + Math.Sin(angle)));
            Canvas.SetTop(row, radius * (1 - Math.Cos(angle)));
            circle.Children.Add(row);
        }

        return circle;
    }
}
