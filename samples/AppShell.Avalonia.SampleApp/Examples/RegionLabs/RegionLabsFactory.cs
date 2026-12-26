namespace AppShell.Avalonia.SampleApp.Examples.RegionLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;

internal static class RegionLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var session = new AppShellSession();
        Control body = id switch
        {
            RecipeId.Split => Orders(session),
            RecipeId.Mail or RecipeId.LatestSelection => new MailReader().Create(id == RecipeId.LatestSelection),
            RecipeId.TwoRegions or RecipeId.BackRegion => Documents.Create(session, id == RecipeId.BackRegion),
            RecipeId.SelectionRollback => Invoices.Create(session),
            RecipeId.EditConflict => AddressEditor.Create(session),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        var section = new ShellSection { Id = "regions", Header = Pick("Просмотр", "Preview"), Content = Page(body) };
        NavigationPage.SetHasNavigationBar(section, false);
        AppShell.SetIsNavigationVisible(section, false);
        var shell = new AppShell
            { IsAdaptive = false, Session = session, HandleSystemBack = false, Items = { section }, SelectedIndex = 0 };
        var frame = new Border
        {
            Background = Brushes.White,
            BorderBrush = Brush.Parse("#D9DEEF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = new AppShellOverlayHost { Session = session, Content = shell, ApplySafeAreaPadding = false }
        };
        frame.DetachedFromVisualTree += async (_, _) => await session.DisposeAsync();
        return frame;
    }

    private static Control Orders(AppShellSession session)
    {
        var list = new ListBox
            { ItemsSource = new[] { Pick("№ 371", "#371"), Pick("№ 372", "#372"), Pick("№ 373", "#373") } };
        var detail = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var split = new SplitView
        {
            DisplayMode = SplitViewDisplayMode.Inline, OpenPaneLength = 100, IsPaneOpen = true,
            Pane = list, Content = detail
        };
        var toggle = new Button { Content = Pick("Скрыть список", "Hide list") };
        toggle.Click += (_, _) =>
        {
            split.IsPaneOpen = !split.IsPaneOpen;
            toggle.Content = split.IsPaneOpen
                ? Pick("Скрыть список", "Hide list")
                : Pick("Показать список", "Show list");
        };
        var status = Note("");
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            var (buyer, address, order) = list.SelectedIndex switch
            {
                0 => (Pick("Анна", "Anna"), Pick("Садовая, 12", "12 Garden St"), Pick("Настольная лампа", "Desk lamp")),
                1 => (Pick("Илья", "Ilya"), Pick("Мира, 25", "25 Peace Ave"), Pick("Набор чашек", "Tea set")),
                _ => (Pick("Ольга", "Olga"), Pick("Лесная, 7", "7 Forest St"), Pick("Плед", "Blanket"))
            };
            detail.Content = Stack(Heading(Pick($"Заказ {list.SelectedItem}", $"Order {list.SelectedItem}")),
                Note(order), Note(buyer), Note(address));
            status.Text = session.Navigation.CanGoBack
                ? Pick("Есть история переходов", "Back history available")
                : Pick("История переходов пуста", "Back history is empty");
        };
        list.Loaded += (_, _) => list.SelectedIndex = 0;
        return Layout(Stack(Note(Pick(
            "Выберите другой заказ. Спрячьте список и проверьте, что карточка осталась открыта.",
            "Select another order. Hide the list and check that its details stay open.")), toggle), split, status);
    }

    internal static ContentPage Page(Control body)
    {
        var page = new ContentPage { Content = body, Background = Brushes.White };
        NavigationPage.SetHasNavigationBar(page, false);
        AppShell.SetIsNavigationVisible(page, false);
        return page;
    }

    internal static NavigationPage Host(NavigationRegion region, bool clear = false)
    {
        var host = new NavigationPage();
        NavigationPage.SetHasNavigationBar(host, false);
        AppShell.SetRegion(host, region);
        AppShell.SetClearRootOnBack(host, clear);
        return host;
    }

    internal static TextBlock Note(string text) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#475569")
    };

    internal static TextBlock Heading(string text) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#3730A3"),
        FontSize = 17, FontWeight = FontWeight.SemiBold
    };

    internal static Button ActionButton(string caption, Func<Task> run, bool primary = false)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = caption, TextWrapping = TextWrapping.Wrap },
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (primary) button.Classes.Add("primary");
        button.Click += async (_, _) => await run();
        return button;
    }

    internal static StackPanel Stack(params Control[] controls)
    {
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(10) };
        foreach (var control in controls) panel.Children.Add(control);
        return panel;
    }

    internal static Grid Columns(Control left, Control right, string widths = "*,*")
    {
        Grid.SetColumn(right, 1);
        return new Grid
            { ColumnDefinitions = new ColumnDefinitions(widths), ColumnSpacing = 6, Children = { left, right } };
    }

    internal static Grid Layout(Control top, Control center, Control bottom)
    {
        Grid.SetRow(center, 1);
        Grid.SetRow(bottom, 2);
        return new Grid
        {
            Margin = new Thickness(12), RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 10,
            Children = { top, center, bottom }
        };
    }
}
