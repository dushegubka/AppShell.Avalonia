namespace AppShell.Avalonia.SampleApp.Examples.MenuLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::Avalonia.Animation;
using global::Avalonia.Styling;
using static MenuLabsFactory;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class DrawerLabs
{
    internal static Control Build(AppShell shell, RecipeId id)
    {
        var tools = new WrapPanel();
        var body = Column(tools);
        if (id == RecipeId.Inspector)
        {
            var preview = Inspector(shell, body, tools);
            AttachWorkspace(shell, body);
            return preview;
        }

        var search = Panel(shell, tools, Pick("Поиск", "Search"), DrawerPlacement.Top, 216);
        var query = new TextBox { PlaceholderText = Pick("Номер или город", "Flight or city") };
        var results = Label(Pick("Введите 5040 или название города.", "Enter 5040 or a city name."));
        search.Drawer = Column(CloseRow(search, Pick("Поиск рейса", "Flight search")), query, results);
        search.Opened += (_, _) => query.Focus();
        string[] flights =
        [
            Pick("SU 1432   ·   Казань", "SU 1432   ·   Kazan"),
            Pick("FV 6124   ·   Москва", "FV 6124   ·   Moscow"),
            Pick("S7 5040   ·   Омск", "S7 5040   ·   Omsk")
        ];
        query.TextChanged += (_, _) =>
        {
            var term = query.Text?.Trim() ?? "";
            if (term.Length == 0)
            {
                results.Text = Pick("Введите 5040 или название города.", "Enter 5040 or a city name.");
                return;
            }

            var matches = flights.Where(flight => flight.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
            results.Text = matches.Length switch
            {
                0 => Pick("Совпадений нет", "No matches"),
                1 => Pick($"Найден 1 рейс  ·  {matches[0]}", $"1 match  ·  {matches[0]}"),
                _ => string.Join("   /   ", matches)
            };
        };
        body.Children.Add(Label(Pick("Вылеты сегодня", "Departures today"), 21));
        foreach (var flight in flights)
            body.Children.Add(Label(flight));

        switch (id)
        {
            case RecipeId.FourEdges:
                AddTools(shell, tools, body, flights);
                break;
            case RecipeId.ContentShade:
                var status = Label(Pick("●   Сервер доступен", "●   Server online"));
                status.Foreground = Brush.Parse("#08755B");
                status.Margin = new Thickness(16, 10);
                shell.Header = status;
                var shade = new CheckBox { Content = Pick("Затемнять и шапку", "Dim the header too") };
                Drawer.SetBackdropScope(search, DrawerBackdropScope.Content);
                shade.IsCheckedChanged += (_, _) => Drawer.SetBackdropScope(search,
                    shade.IsChecked == true ? DrawerBackdropScope.Shell : DrawerBackdropScope.Content);
                body.Children.Insert(0, shade);
                break;
            case RecipeId.Motion:
                var animations = new ComboBox
                {
                    ItemsSource = new[] { Pick("Сдвиг и прозрачность", "Slide and fade"), Pick("Сдвиг", "Slide") },
                    SelectedIndex = 0
                };
                var frames = new KeyFrameTransition { Enter = Fade(0, 1, -24, 0), Exit = Fade(1, 0, 0, -32) };
                Drawer.SetTransition(search, frames);
                animations.SelectionChanged += (_, _) =>
                    Drawer.SetTransition(search, animations.SelectedIndex == 0 ? frames : new DrawerSlide());
                body.Children.Insert(0, animations);
                break;
            case RecipeId.Search:
                var split = new CheckBox { Content = Pick("Сдвигать страницу", "Push content") };
                split.IsCheckedChanged += (_, _) =>
                    search.DrawerLayoutBehavior = split.IsChecked == true
                        ? DrawerLayoutBehavior.Split
                        : DrawerLayoutBehavior.Overlay;
                body.Children.Insert(0, split);
                break;
        }

        AttachWorkspace(shell, body);
        return shell;
    }

    private static void AttachWorkspace(AppShell shell, StackPanel body)
    {
        shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Tabs, Placement = Dock.Bottom });
        var section = AddSection(shell, "workspace", Pick("Рабочая область", "Workspace"), body);
        AppShell.SetIsNavigationVisible(section, false);
        AppShell.SetIsNavigationVisible((ContentPage)section.Content!, false);
    }

    private static DrawerPage Panel(AppShell shell, WrapPanel tools, string name, DrawerPlacement placement,
        double length)
    {
        var drawer = new DrawerPage
        {
            DrawerPlacement = placement,
            DrawerLength = length,
            DrawerBreakpointLength = 0,
            DrawerLayoutBehavior = DrawerLayoutBehavior.Overlay,
            DrawerBehavior = DrawerBehavior.Flyout,
            DrawerBackground = Brushes.White,
            BackdropBrush = Brush.Parse("#66313862")
        };
        Drawer.SetTransition(drawer, new DrawerSlide());
        shell.Drawers.Add(drawer);
        var button = ActionButton(name, () => drawer.IsOpen = !drawer.IsOpen);
        button.Margin = new Thickness(0, 0, 6, 6);
        tools.Children.Add(button);
        return drawer;
    }

    private static DockPanel CloseRow(DrawerPage drawer, string title)
    {
        var close = new Button { Content = Pick("Закрыть", "Close") };
        close.Click += (_, _) => drawer.IsOpen = false;
        DockPanel.SetDock(close, Dock.Right);
        var heading = Label(title, 17);
        heading.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center;
        return new DockPanel { Children = { close, heading } };
    }

    private static Control Inspector(AppShell shell, StackPanel body, WrapPanel tools)
    {
        var name = Pick("Свойства", "Properties");
        var inspector = Panel(shell, tools, name, DrawerPlacement.Right, 236);
        Drawer.GetLayouts(inspector).Add(new DrawerLayout
        {
            Placement = DrawerPlacement.Bottom, Length = 220, LayoutBehavior = DrawerLayoutBehavior.Overlay
        });
        Drawer.GetLayouts(inspector).Add(new DrawerLayout
        {
            MinWidth = 540, Placement = DrawerPlacement.Right, Length = 230,
            LayoutBehavior = DrawerLayoutBehavior.Split,
            IsResizable = true
        });
        var part = Label("");
        var mass = Label("");
        inspector.Drawer = Column(CloseRow(inspector, name), part, mass);
        var selection = Label("");

        void Select(string item, string weight)
        {
            selection.Text = item;
            part.Text = item;
            mass.Text = weight;
            inspector.IsOpen = true;
        }

        body.Children.Add(Label(Pick("Сборка № 24", "Assembly 24"), 21));
        body.Children.Add(selection);
        body.Children.Add(ActionButton(Pick("Вал", "Shaft"), () => Select(Pick("Вал  ·  08", "Shaft  ·  08"),
            Pick("Сталь   ·   850 г", "Steel   ·   850 g"))));
        body.Children.Add(ActionButton(Pick("Втулка", "Bushing"), () => Select(Pick("Втулка  ·  12", "Bushing  ·  12"),
            Pick("Латунь   ·   64 г", "Brass   ·   64 g"))));
        Select(Pick("Вал  ·  08", "Shaft  ·  08"), Pick("Сталь   ·   850 г", "Steel   ·   850 g"));
        return WidthPicker(shell, 320, 560);
    }

    private static void AddTools(AppShell shell, WrapPanel tools, StackPanel body, string[] flights)
    {
        var current = Label(flights[0], 17);
        body.Children.Add(Label(Pick("Выбранный рейс", "Selected flight")));
        body.Children.Add(current);
        var links = Panel(shell, tools, Pick("Ярлыки", "Shortcuts"), DrawerPlacement.Left, 216);
        var choices = Column(CloseRow(links, Pick("Рейсы", "Flights")));
        foreach (var flight in flights)
            choices.Children.Add(ActionButton(flight, () =>
            {
                current.Text = flight;
                links.IsOpen = false;
            }));
        links.Drawer = choices;
        var info = Panel(shell, tools, Pick("О рейсе", "Flight details"), DrawerPlacement.Right, 228);
        var value = Label(current.Text ?? "");
        info.Opened += (_, _) => value.Text = current.Text;
        info.Drawer = Column(CloseRow(info, Pick("Рейс", "Flight")), value, Label(Pick("Идёт посадка", "Boarding")));
        var notes = Panel(shell, tools, Pick("Заметки", "Notes"), DrawerPlacement.Bottom, 172);
        notes.Drawer = Column(CloseRow(notes, Pick("Заметки", "Notes")),
            new TextBox { AcceptsReturn = true, MinHeight = 68, PlaceholderText = Pick("Новая заметка", "New note") });
    }

    private static Animation Fade(double from, double to, double start, double end) => new()
    {
        Duration = TimeSpan.FromMilliseconds(320),
        Children =
        {
            new KeyFrame
            {
                Cue = new Cue(0),
                Setters = { new Setter(Visual.OpacityProperty, from), new Setter(TranslateTransform.YProperty, start) }
            },
            new KeyFrame
            {
                Cue = new Cue(1),
                Setters = { new Setter(Visual.OpacityProperty, to), new Setter(TranslateTransform.YProperty, end) }
            }
        }
    };
}
