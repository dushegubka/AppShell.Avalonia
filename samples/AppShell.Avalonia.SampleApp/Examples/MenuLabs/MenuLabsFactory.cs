namespace AppShell.Avalonia.SampleApp.Examples.MenuLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class MenuLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var session = new AppShellSession();
        var shell = new AppShell
        {
            Session = session,
            HandleSystemBack = false,
            Background = Brushes.White,
            ClipToBounds = true
        };
        var body = id switch
        {
            RecipeId.Search or RecipeId.Motion or RecipeId.Inspector or RecipeId.FourEdges or RecipeId.ContentShade =>
                DrawerLabs.Build(shell, id),
            _ => MenuExamples.Build(shell, id)
        };
        shell.SelectedIndex = 0;
        var hint = new Border
        {
            Background = Brush.Parse("#EEF1FF"),
            Padding = new Thickness(14, 10),
            Child = Label(Instructions(id))
        };
        DockPanel.SetDock(hint, Dock.Top);
        var frame = new Border
        {
            Background = Brushes.White,
            BorderBrush = Brush.Parse("#D9DEEF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = new DockPanel { Children = { hint, body } }
        };
        frame.DetachedFromVisualTree += async (_, _) => await session.DisposeAsync();
        return frame;
    }

    private static string Instructions(RecipeId id) => id switch
    {
        RecipeId.Rail => Pick("Отметьте задачу. Разверните левую панель и снова сверните её. Отметка сохранится.",
            "Check a task. Expand and collapse the left rail. The task stays checked."),
        RecipeId.RightRail => Pick("Раскройте меню справа. Оно появится поверх списка. Нажмите рядом, чтобы закрыть.",
            "Expand the right rail over the list. Tap outside it to close."),
        RecipeId.Search => Pick("Нажмите «Поиск» и введите 5040. Закройте поиск и повторите со сдвигом страницы.",
            "Open Search and enter 5040. Close it and repeat with Push content enabled."),
        RecipeId.Secondary => Pick("Выберите «Орион» сверху, затем «Задачи» снизу. Проект сохранится.",
            "Select Orion at the top, then Tasks at the bottom. The project stays selected."),
        RecipeId.Motion => Pick("Откройте и закройте поиск. Выберите второй переход и сравните движение панели.",
            "Open and close Search. Choose the second transition and compare how the panel moves."),
        RecipeId.Brand => Pick("Включите тёмное меню. Выберите «Почта» и сравните цвет выделения в двух темах.",
            "Enable Dark menu. Open Mail and compare the selection color in both themes."),
        RecipeId.MenuDesign => Pick("Выберите 320, 600 и 900. Нижнее меню сменится полосой значков, затем списком.",
            "Choose 320, 600 and 900 to switch from a bottom bar to an icon rail and then a sidebar."),
        RecipeId.MenuHistory => Pick("Откройте товар при ширине 320, переключитесь на 720 и вернитесь в каталог.",
            "Open the product at 320, switch to 720, then go back to the catalog."),
        RecipeId.FourMenus => Pick("Отметьте задачу и нажимайте кнопки ширины. Проверьте отметку во всех четырёх меню.",
            "Check a task and try each width. Check that the task stays selected across all four menus."),
        RecipeId.Inspector => Pick("Выберите втулку. Сравните свойства снизу при 320 и справа при 560.",
            "Choose Bushing. Compare its properties at the bottom at 320 and on the right at 560."),
        RecipeId.FourEdges => Pick(
            "В «Ярлыках» выберите Москву и откройте «О рейсе». «Поиск» и «Заметки» откроются сверху и снизу.",
            "Choose Moscow in Shortcuts and open Flight details. Search and Notes open at the top and bottom."),
        RecipeId.ContentShade => Pick(
            "Откройте поиск и посмотрите на индикатор сервера. Закройте, включите затемнение шапки и повторите.",
            "Open Search and check the server indicator. Close Search, enable header dimming and try again."),
        RecipeId.MoreMenu => Pick("При ширине 300 выберите «Ещё» → «Профиль». Проверьте, как меняется меню при 480.",
            "At 300, select More → Profile. Switch to 480 to see how many sections fit."),
        RecipeId.SectionTree => Pick(
            "Раскройте «Офис» → «Отчёты» и выберите «Затраты». Кнопка сверху откроет продажи по Id.",
            "Expand Office → Reports and choose Costs. The button above opens Sales by ID."),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    internal static TextBlock Label(string text, double size = 14) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = size > 15 ? FontWeight.SemiBold : FontWeight.Normal,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#374266")
    };

    internal static Button ActionButton(string caption, Action action)
    {
        var button = new Button { Content = caption, Classes = { "primary" } };
        button.Click += (_, _) => action();
        return button;
    }

    internal static StackPanel Column(params Control[] controls)
    {
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        foreach (var control in controls)
            panel.Children.Add(control);
        return panel;
    }

    internal static ContentPage Page(string title, Control body)
    {
        var page = new ContentPage { Header = title, Content = new ScrollViewer { Content = body } };
        NavigationPage.SetHasNavigationBar(page, false);
        return page;
    }

    internal static ShellSection AddSection(AppShell shell, string id, string name, Control content)
    {
        var section = new ShellSection { Id = id, Header = name, Content = Page(name, content) };
        NavigationPage.SetHasNavigationBar(section, false);
        shell.Items.Add(section);
        return section;
    }

    internal static Control WidthPicker(AppShell shell, params int[] widths)
    {
        var viewport = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = shell
        };
        var measure = Label("");
        measure.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center;
        var bar = new WrapPanel { Margin = new Thickness(8) };
        foreach (var width in widths)
        {
            var button = new Button
                { Content = width.ToString(), Margin = new Thickness(3), Padding = new Thickness(9, 6) };
            button.Click += (_, _) =>
            {
                shell.MaxWidth = double.PositiveInfinity;
                shell.Width = width;
                viewport.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            };
            bar.Children.Add(button);
        }

        var reset = new Button { Content = Pick("Авто", "Auto"), Margin = new Thickness(3) };
        reset.Click += (_, _) =>
        {
            shell.Width = double.NaN;
            shell.MaxWidth = double.PositiveInfinity;
            viewport.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        };
        bar.Children.Add(reset);
        bar.Children.Add(measure);
        shell.SizeChanged += (_, e) => measure.Text = $"  {e.NewSize.Width:0} DIP";
        DockPanel.SetDock(bar, Dock.Top);
        return new DockPanel { Children = { bar, viewport } };
    }
}
