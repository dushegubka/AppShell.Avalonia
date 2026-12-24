namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.SampleApp.Composition;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using global::AppShell.Avalonia.SampleApp.ViewModels.Documents;
using global::AppShell.Avalonia.SampleApp.ViewModels.Rename;
using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;
using ShellControl = global::AppShell.Avalonia.Controls.AppShell;

public sealed partial class MainView : UserControl
{
    private readonly DocumentsPage _documents;
    private readonly TravelPage? _travel;
    private const double DemoRailWidth = 232;

    private const double MinimumPageWidth = 320;

    // Two 48-DIP touch targets, row spacing and the search surface's insets.
    private const double SearchHeight = 144;
    private const double CompactSearchHeight = 108;
    private readonly NavigationLayout[] _adaptiveLayouts;

    public MainView() : this(SampleComposition.CreateSession())
    {
    }

    internal MainView(AppShellSession session)
        : this(session, new DocumentWorkflow(session.Navigation, session.Dialogs))
    {
    }

    internal MainView(AppShellSession session, DocumentWorkflow documents, ShellPageTransitions? demoTransitions = null,
        TravelWorkflow? travel = null, DeliveryAddressDemo? delivery = null)
    {
        InitializeComponent();
        _adaptiveLayouts = Shell.NavigationLayouts.ToArray();
        Session = session;
        var navigationDemo = new NavigationDemo(session.Navigation, demoTransitions);
        _documents = new DocumentsPage(session, documents, delivery);
        DocumentsSection.Content = _documents;
        SettingsSection.Content = new SettingsPage(Shell, Layers);
        NotificationsSection.Content = new NotificationsPage(session, Layers);
        if (travel is null)
        {
            Shell.Items.Remove(TravelSection);
        }
        else
        {
            _travel = new TravelPage(travel);
            TravelSection.Content = _travel;
        }

        NavigationDemoSection.Header = NavigationDemo.Title;
        NavigationDemoSection.RootPageRequest = new ShellPageRequest(navigationDemo.CreateRootAsync);
        Shell.Session = session;
        Layers.Session = session;
    }

    internal AppShellSession Session { get; }
    internal ShellControl ShellControl => Shell;
    internal AppShellOverlayHost OverlayHost => Layers;
    internal string? LastTicketScanStatus => _travel?.ScanStatus;
    internal Task PopupRenameOperation => _documents.PopupRenameOperation;

    private void ChangeAppearance(object? sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: ComboBoxItem { Tag: ThemeVariant theme } } &&
            TopLevel.GetTopLevel(this) is { } window)
        {
            window.RequestedThemeVariant = theme;
        }
    }

    private void UpdateWorkspace(object? sender, SizeChangedEventArgs args)
    {
        Shell.Classes.Set("narrow", args.NewSize.Width < 720);
        var fits = args.NewSize.Width >= MinimumPageWidth + DemoRailWidth;
        if (!fits && ReferenceEquals(LayoutPicker.SelectedItem, InlineRail))
        {
            LayoutPicker.SelectedItem = OverlayRail;
        }

        InlineRail.IsEnabled = fits;
    }

    private void UpdatePreview(object? sender, RoutedEventArgs args)
    {
        if (!IsInitialized || LayoutPicker.SelectedItem is not ComboBoxItem choice)
        {
            return;
        }

        var layouts = CustomMenu.IsChecked == true && CustomMenu.Tag is IReadOnlyList<NavigationLayout> custom
            ? custom
            : _adaptiveLayouts;
        Shell.IsRailExpanded = false;
        var rules = Shell.NavigationLayouts;
        rules.Clear();
        if (choice.Tag is null)
        {
            rules.AddRange(layouts);
            return;
        }

        var kind = choice.Tag is NavigationMenu menu ? menu : NavigationMenu.Rail;
        var rule = layouts.FirstOrDefault(layout => layout.Menu == kind);
        if (rule is null)
        {
            rules.Add(new NavigationLayout
            {
                Menu = kind,
                MenuTemplate = CustomMenu.IsChecked == true ? this.FindResource("AccentMenu") as IDataTemplate : null,
                Placement = kind switch
                {
                    NavigationMenu.Tree or NavigationMenu.Accordion or NavigationMenu.DualRail => Dock.Left,
                    NavigationMenu.Dock or NavigationMenu.Radial => Dock.Bottom,
                    _ => Dock.Top
                },
                Width = kind switch
                {
                    NavigationMenu.Tree or NavigationMenu.Accordion => 202,
                    NavigationMenu.DualRail => 292,
                    _ => double.NaN
                },
                Labels = kind is NavigationMenu.Dock or NavigationMenu.DualRail or NavigationMenu.Radial
                    ? NavigationLabels.Never
                    : NavigationLabels.Always,
                Spacing = 4
            });
            return;
        }

        rules.Add(new NavigationLayout
        {
            Menu = kind,
            ItemTemplate = rule.ItemTemplate,
            MenuTemplate = rule.MenuTemplate,
            Placement = rule.Placement,
            Labels = rule.Labels,
            Width = rule.Width,
            Spacing = rule.Spacing,
            Margin = rule.Margin,
            Padding = rule.Padding,
            CornerRadius = rule.CornerRadius,
            HorizontalAlignment = rule.HorizontalAlignment,
            Distribution = rule.Distribution,
            GroupDisplay = rule.GroupDisplay,
            IsFloating = rule.IsFloating,
            ExpandedWidth = rule.ExpandedWidth,
            ShowExpandButton = rule.ShowExpandButton,
            ExpansionMode = choice.Tag is SplitViewDisplayMode mode ? mode : rule.ExpansionMode
        });
    }

    private void UpdateDrawerLayout(object? sender, RoutedEventArgs args)
    {
        if (!IsInitialized || SearchDrawer.Bounds is { Width: <= 0 } or { Height: <= 0 })
        {
            return;
        }

        var area = SearchDrawer.Bounds;
        var compact = area.Height < 400;
        SearchDrawer.Classes.Set("compact", compact);
        NotesDrawer.Classes.Set("compact", compact);
        SearchDrawer.DrawerLength = compact ? CompactSearchHeight : SearchHeight;
        NotesDrawer.DrawerLength = compact ? 84 : 148;

        var pushSearch = PushSearchContent.IsChecked == true;
        var pushNotes = PushNotesContent.IsChecked == true;
        SearchDrawer.DrawerLayoutBehavior = pushSearch ? DrawerLayoutBehavior.Split : DrawerLayoutBehavior.Overlay;
        NotesDrawer.DrawerLayoutBehavior = pushNotes ? DrawerLayoutBehavior.Split : DrawerLayoutBehavior.Overlay;

        var notesOpen = NotesToggle.IsChecked == true;
        var top = pushSearch && SearchToggle.IsChecked == true ? SearchDrawer.DrawerLength : 0;
        var bottom = pushNotes && notesOpen ? NotesDrawer.DrawerLength : 0;
        var insets = new Thickness(0, top, 0, bottom);
        ShortcutsDrawer.Margin = insets;

        // Wider Drawer.Layouts override the inspector's default placement and length.
        var below = MoveInspectorBelow.IsChecked == true && !notesOpen && ShortcutsToggle.IsChecked != true;
        InspectorDrawer.DrawerPlacement = below ? DrawerPlacement.Bottom : DrawerPlacement.Right;
        InspectorDrawer.DrawerLength = below
            ? Math.Clamp(area.Height - top, 0, 192)
            : Math.Clamp(area.Width - ShortcutsDrawer.DrawerLength, 184, 264);
        InspectorDrawer.Margin = InspectorDrawer.DrawerPlacement == DrawerPlacement.Bottom ? default : insets;
    }

    private void FocusSearch(object? sender, RoutedEventArgs args)
    {
        // On touch devices let the user summon the keyboard by tapping the field.
        if (TopLevel.GetTopLevel(this) is Window)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (SearchDrawer.IsOpen && SearchInput.IsEffectivelyVisible)
                {
                    SearchInput.Focus();
                }
            }, DispatcherPriority.Loaded);
        }
    }

    private void ChangeSearchBackdrop(object? sender, SelectionChangedEventArgs args)
    {
        if (!IsInitialized || sender is not ComboBox { SelectedItem: ComboBoxItem choice })
        {
            return;
        }

        var layouts = Drawer.GetLayouts(SearchDrawer);
        layouts.Clear();
        if (choice.Tag is DrawerBackdropScope scope)
        {
            Drawer.SetBackdropScope(SearchDrawer, scope);
            return;
        }

        Drawer.SetBackdropScope(SearchDrawer, DrawerBackdropScope.Shell);
        layouts.Add(new DrawerLayout { MinWidth = 720, BackdropScope = DrawerBackdropScope.Content });
    }

    private void ToggleNavigationEvents(object? sender, RoutedEventArgs args) =>
        EventsPanel.Display(EventToggle.IsChecked == true ? Session.NavigationEvents : null);

    private async void BackFromFilters(object? sender, RoutedEventArgs args) =>
        await Session.Navigation.GoBackAsync();

    private void ApplyFilters(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DocumentFilterViewModel editor })
        {
            editor.Apply();
        }
    }

    private void KeepEditingRename(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DiscardRenameViewModel prompt })
        {
            prompt.KeepEditing();
        }
    }

    private void DiscardRename(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DiscardRenameViewModel prompt })
        {
            prompt.Discard();
        }
    }
}
