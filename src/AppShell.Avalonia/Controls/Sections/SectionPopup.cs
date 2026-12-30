namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Threading;

/// <summary>A single native flyout navigates a subtree without pushing pages or chaining popups.</summary>
internal sealed class SectionPopup
{
    private const string BackLabel = "Back";
    private const string BackTitle = "Back, {0}";
    private readonly AppShell _shell;
    private readonly SectionMenu _menu;
    private Flyout? _flyout;
    private Button? _anchor;
    private NavigationNode? _root;
    private NavigationNode? _level;
    private int _first;
    private bool _drill;

    internal SectionPopup(AppShell shell, SectionMenu menu)
    {
        _shell = shell;
        _menu = menu;
    }

    internal bool IsOpen => _flyout?.IsOpen == true;
    internal bool IsOverflow => IsOpen && _root is null;

    internal void Open(Button anchor, NavigationNode? root, bool drill, int first = 0)
    {
        Close();
        _anchor = anchor;
        _level = _root = root;
        _drill = drill;
        _first = first;
        var popup = new Flyout
        {
            FlyoutPresenterTheme = _shell.PresentedMenu == NavigationMenu.Radial
                ? _shell.FindResource("AppShell.NavigationRadialFlyout") as global::Avalonia.Styling.ControlTheme
                : root is null
                    ? _shell.Menu.Host?.Presenter?.OverflowMenuTheme
                    : null,
            Placement = _shell.TabStripPlacement switch
            {
                Dock.Left => PlacementMode.RightEdgeAlignedTop,
                Dock.Right => PlacementMode.LeftEdgeAlignedTop,
                Dock.Bottom => PlacementMode.Top,
                _ => PlacementMode.Bottom
            }
        };
        _flyout = popup;
        popup.Closed += OnClosed;
        FlyoutBase.SetAttachedFlyout(anchor, popup);
        ShowLevel();
        popup.ShowAt(anchor);
        _shell.AttachedSession?.Publish();
    }

    internal void Enter(NavigationNode node)
    {
        _level = node;
        ShowLevel();
    }

    private void ShowLevel(NavigationNode? restore = null)
    {
        var items = _level?.Children ?? _menu.Items.Skip(_first);
        var kind = _shell.PresentedMenu;
        var radial = kind == NavigationMenu.Radial;
        var mega = kind == NavigationMenu.MegaMenu && _level is not null;
        var width = radial ? 508 : mega ? Math.Min(4, _level!.Children.Count) * 204 : 292;
        var content = new DockPanel
        {
            Width = Math.Min(width, Math.Max(1, _shell.Bounds.Width - 36)),
            MaxHeight = Math.Max(44, _shell.Bounds.Height * 0.72)
        };
        content.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        Button? goBack = null;
        if (_drill && !radial)
        {
            var title = _level?.Group?.Header as string ?? _anchor?.Content as string;
            var back = new Button
            {
                Name = "PART_GroupBack", Content = title, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left, MinHeight = 44,
                Theme = _shell.FindResource("AppShell.NavigationBack") as global::Avalonia.Styling.ControlTheme
            };
            AutomationProperties.SetName(back, title is null ? BackLabel : string.Format(BackTitle, title));
            goBack = back;
            back.Click += OnBack;
            DockPanel.SetDock(back, Dock.Top);
            content.Children.Add(back);
        }

        Control list;
        if (mega)
        {
            list = SectionPanels.Columns(_menu, items, content.Width);
        }
        else if (radial)
        {
            var center = new Button
            {
                Theme = _shell.FindResource("AppShell.NavigationButton") as global::Avalonia.Styling.ControlTheme,
                Name = "PART_RadialCenter", Content = _level is null ? SectionPanels.CloseLabel : BackLabel,
                Padding = new global::Avalonia.Thickness(4)
            };
            center.Click += OnBack;
            if (SectionPanels.Circle(_menu, _level?.Children ?? _menu.Items, content.Width,
                    content.MaxHeight, center) is { } circle)
            {
                content.Width = circle.Width;
                list = new Border
                {
                    Theme = _shell.FindResource("AppShell.NavigationWheel") as global::Avalonia.Styling.ControlTheme,
                    Child = circle
                };
            }
            else
            {
                DockPanel.SetDock(center, Dock.Top);
                content.Children.Add(center);
                list = new Border
                {
                    Theme = _shell.FindResource("AppShell.NavigationWheel") as global::Avalonia.Styling.ControlTheme,
                    CornerRadius = new global::Avalonia.CornerRadius(14),
                    Child = SectionPanels.Columns(_menu, items, content.Width)
                };
            }
        }
        else if (_drill)
        {
            var panel = new StackPanel();
            foreach (var node in items)
            {
                panel.Children.Add(_menu.Row(node, true, _level is not null));
            }

            list = panel;
        }
        else
        {
            list = _menu.Tree(items, _level is null);
        }

        content.Children.Add(new ScrollViewer
        {
            Theme = _shell.FindResource("AppShell.NavigationScroll") as global::Avalonia.Styling.ControlTheme,
            Content = list, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        });
        _flyout!.Content = content;
        Dispatcher.UIThread.Post(() =>
        {
            if (ReferenceEquals(_flyout?.Content, content) && IsOpen)
            {
                (SectionMenu.FocusTarget(list, restore) ?? goBack)?.Focus();
            }
        }, DispatcherPriority.Loaded);
    }

    internal bool Back()
    {
        if (!IsOpen)
        {
            return false;
        }

        if (_drill && _level != _root)
        {
            var branch = _level;
            _level = branch?.Parent;
            ShowLevel(branch);
        }
        else
        {
            Close();
        }

        return true;
    }

    internal void Close() => _flyout?.Hide();

    private void OnBack(object? sender, RoutedEventArgs e) => Back();

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = Back();
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (sender is not Flyout popup || !ReferenceEquals(_flyout, popup))
        {
            return;
        }

        popup.Closed -= OnClosed;
        popup.Content = null;
        _flyout = null;
        if (_anchor is { } anchor)
        {
            FlyoutBase.SetAttachedFlyout(anchor, null);
            _anchor = null;
        }

        _level = _root = null;
        _shell.AttachedSession?.Publish();
    }
}
