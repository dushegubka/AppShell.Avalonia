namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;

/// <summary>Renders a native button for a section or a group, including in an independent popup root.</summary>
internal sealed class NavigationRow
{
    internal const string ActiveSection = "Selected section";
    private const string ActiveGroup = "Contains selected section";
    private readonly AppShell _shell;
    private readonly NavigationNode _node;
    private readonly Button _button;
    private readonly bool _compact;
    private readonly bool _list;
    private readonly bool _showIcon;
    private readonly int _step;
    private Border? _number;
    private ContentPresenter? _title;
    private ContentPresenter? _icon;
    private ContentPresenter? _badge;

    internal NavigationRow(AppShell shell, NavigationNode node, bool list, bool showIcon, int step)
    {
        _shell = shell;
        _node = node;
        _list = list;
        _showIcon = showIcon;
        _step = step;
        _compact = !list && shell.PresentedMenu is NavigationMenu.Bar or NavigationMenu.Rail or
            NavigationMenu.Dock or NavigationMenu.Grid or NavigationMenu.Launcher or NavigationMenu.Radial or
            NavigationMenu.DualRail;
        var roleTheme = !list && shell.PresentedMenu == NavigationMenu.MegaMenu
            ? shell.FindResource("AppShell.NavigationCategory") as ControlTheme
            : null;
        if (roleTheme is null && node.Group is not null)
        {
            roleTheme = shell.FindResource("AppShell.NavigationGroup") as ControlTheme;
        }

        _button = new Button
        {
            DataContext = node,
            Theme = roleTheme ?? shell.FindResource("AppShell.NavigationRow") as ControlTheme,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = list ? HorizontalAlignment.Stretch : HorizontalAlignment.Center
        };
        _button.Classes.Set("compact", _compact);
        _button.Classes.Set("tabs", !list && shell.PresentedMenu == NavigationMenu.Tabs);
        _button.Classes.Set("branch", node.Group is not null);
        if (!list)
        {
            var role = shell.PresentedMenu switch
            {
                NavigationMenu.Grid => "tile",
                NavigationMenu.Launcher => "application",
                NavigationMenu.MegaMenu => "category",
                NavigationMenu.Radial => "radial",
                NavigationMenu.Dock => "dock",
                NavigationMenu.Stepper => "step",
                _ => null
            };
            if (role is not null)
            {
                _button.Classes.Add(role);
            }
        }

        _button.AttachedToVisualTree += OnAttached;
        _button.DetachedFromVisualTree += OnDetached;
    }

    internal Button Button => _button;

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        _node.PropertyChanged += OnNodeChanged;
        if (_node.Group is { } group)
        {
            group.PropertyChanged += OnHeaderChanged;
        }
        else
        {
            _node.Section!.PropertyChanged += OnHeaderChanged;
        }

        BuildHeader();
        Update();
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        _node.PropertyChanged -= OnNodeChanged;
        if (_node.Group is { } group)
        {
            group.PropertyChanged -= OnHeaderChanged;
        }
        else
        {
            _node.Section!.PropertyChanged -= OnHeaderChanged;
        }

        // A visual used as a section icon must be free to join the next layout.
        if (_icon is not null)
        {
            _icon.Content = null;
            _title!.Content = null;
            _badge!.Content = null;
            _icon = _title = _badge = null;
        }

        _button.ContentTemplate = null;
        _button.Content = null;
        _number = null;
    }

    private void BuildHeader()
    {
        var entry = _node.Entry;
        // A hidden overflow anchor can still own the original Control. Data templates can be used twice.
        var canTemplate = _showIcon || (entry?.Section.Header ?? _node.Group?.Header) is not Control &&
            (entry?.Section.Icon ?? _node.Group?.Icon) is not Control &&
            (entry?.Section.Badge ?? _node.Group?.Badge) is not Control;
        if (canTemplate && entry is not null && _shell.ItemTemplate is { } item)
        {
            SetTemplate(entry.Item, item);
            return;
        }

        if (canTemplate && _node.Group is { } group)
        {
            if ((_shell.CurrentLayout?.GroupTemplate ?? _shell.NavigationGroupTemplate) is { } template)
            {
                SetTemplate(group, template);
                return;
            }
        }
        else if (canTemplate && entry is not null &&
                 (_shell.Menu.Host?.Presenter?.ItemTemplate ?? _shell.CurrentLayout?.ItemTemplate ??
                     _shell.NavigationItemTemplate) is { } leaf &&
                 !ReferenceEquals(leaf, _shell.FindResource("AppShell.DefaultMenuHeader")))
        {
            SetTemplate(entry, leaf);
            return;
        }

        _icon = new ContentPresenter
            { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        _title = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center, RecognizesAccessKey = true };
        if (_list || _shell.PresentedMenu is NavigationMenu.Grid or NavigationMenu.Launcher or NavigationMenu.DualRail)
        {
            _title.TextWrapping = TextWrapping.Wrap;
        }

        if (_compact)
        {
            _title.TextAlignment = TextAlignment.Center;
        }

        _badge = new ContentPresenter
        {
            Theme = _shell.FindResource("AppShell.NavigationBadge") as ControlTheme,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0)
        };
        var line = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(_badge, Dock.Right);
        line.Children.Add(_badge);
        line.Children.Add(_title);
        var header = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        _icon.Margin = _compact ? new Thickness(0, 0, 0, 3) : new Thickness(0, 0, 8, 0);
        DockPanel.SetDock(_icon, _compact ? Dock.Top : Dock.Left);
        header.Children.Add(_icon);
        header.Children.Add(line);
        _button.Content = header;
    }

    private Border StepNumber() => _number ??= new Border
    {
        Theme = _shell.FindResource("AppShell.NavigationStep") as ControlTheme,
        Child = new TextBlock
        {
            Text = _step.ToString(System.Globalization.CultureInfo.CurrentCulture),
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        }
    };

    private void SetTemplate(object data, IDataTemplate template)
    {
        if (_step > 0)
        {
            _button.Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children = { StepNumber(), new ContentPresenter { Content = data, ContentTemplate = template } }
            };
            return;
        }

        _button.Content = data;
        _button.ContentTemplate = template;
    }

    private void OnNodeChanged(object? sender, AvaloniaPropertyChangedEventArgs change) => Update();

    private void OnHeaderChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == Page.HeaderProperty || change.Property == Page.HeaderTemplateProperty ||
            change.Property == Page.IconProperty || change.Property == Page.IconTemplateProperty ||
            change.Property == ShellSection.BadgeProperty || change.Property == AutomationProperties.NameProperty ||
            sender is SectionGroup)
        {
            if (!_showIcon && (change.NewValue is Control || change.OldValue is Control))
            {
                _button.ContentTemplate = null;
                _button.Content = null;
                _number = null;
                _title = _icon = _badge = null;
                BuildHeader();
            }

            Update();
        }
    }

    private void Update()
    {
        var section = _node.Section;
        var title = section?.Header ?? _node.Group?.Header;
        _button.IsEnabled = _node.IsEnabled;
        _button.Classes.Set("active", _node.IsActive);
        if (_step > 0)
        {
            StepNumber().Classes.Set("active", _node.IsActive);
        }

        _button.Classes.Set("expanded", _node.IsExpanded);
        var name = section is null ? null : AutomationProperties.GetName(section);
        if (string.IsNullOrWhiteSpace(name))
        {
            name = title switch
            {
                TextBlock text => text.Text,
                Control control => AutomationProperties.GetName(control),
                _ => title?.ToString()
            } ?? section?.Id ?? string.Empty;
        }

        AutomationProperties.SetName(_button, name);
        AutomationProperties.SetItemStatus(_button, _node.IsActive
            ? section is null ? ActiveGroup : ActiveSection
            : null);
        if (_title is null)
        {
            return;
        }

        var icon = _showIcon ? section?.Icon ?? _node.Group?.Icon : null;
        if (_step > 0)
        {
            icon = _number;
        }

        var badge = section?.Badge ?? _node.Group?.Badge;
        // Overflowed rows are clipped but still own their visuals.
        if (!_showIcon && badge is Control)
        {
            badge = null;
        }

        _title.ContentTemplate = _showIcon || title is not Control ? section?.HeaderTemplate : null;
        _title.Content = !_showIcon && title is null or Control ? name : title;
        _title.IsVisible = _list || icon is null || _shell.NavigationLabels == NavigationLabels.Always ||
                           _shell.NavigationLabels == NavigationLabels.SelectedOnly && _node.IsActive;
        _icon!.ContentTemplate = _step > 0 ? null : section?.IconTemplate;
        _icon.Content = icon;
        _icon.IsVisible = icon is not null;
        _badge!.Content = badge;
        _badge.IsVisible = badge is not null;
    }
}
