namespace AppShell.Avalonia.SampleApp.Examples.MenuLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static MenuLabsFactory;

internal static class MenuExamples
{
    internal static Control Build(AppShell shell, RecipeId id)
    {
        switch (id)
        {
            case RecipeId.SectionTree:
                return Tree(shell);
            case RecipeId.MoreMenu:
                return Overflow(shell);
            case RecipeId.Secondary:
                return Projects(shell);
            case RecipeId.MenuHistory:
                Catalog(shell);
                shell.NavigationLayouts.Add(new NavigationLayout
                {
                    Menu = NavigationMenu.Bar, Placement = Dock.Bottom, MenuTemplate = CustomBar()
                });
                shell.NavigationLayouts.Add(Rail(720));
                return WidthPicker(shell, 320, 720);
        }

        AddWorkspace(shell, id);
        switch (id)
        {
            case RecipeId.Rail:
            case RecipeId.RightRail:
                shell.NavigationLayouts.Add(Rail(0, id == RecipeId.RightRail));
                return shell;
            case RecipeId.Brand:
                return Palette(shell);
            case RecipeId.FourMenus:
                shell.NavigationLayouts.Add(new NavigationLayout
                    { Menu = NavigationMenu.Drawer, Placement = Dock.Left, Width = 192 });
                shell.NavigationLayouts.Add(new NavigationLayout
                    { MinWidth = 360, Menu = NavigationMenu.Bar, Placement = Dock.Bottom });
                shell.NavigationLayouts.Add(Rail(510));
                shell.NavigationLayouts.Add(new NavigationLayout
                    { MinWidth = 700, Menu = NavigationMenu.Sidebar, Placement = Dock.Left, Width = 182 });
                return WidthPicker(shell, 300, 380, 520, 720);
            case RecipeId.MenuDesign:
                shell.NavigationLayouts.Add(new NavigationLayout
                    { Menu = NavigationMenu.Bar, Placement = Dock.Bottom });
                shell.NavigationLayouts.Add(Rail(600));
                shell.NavigationLayouts.Add(new NavigationLayout
                    { MinWidth = 900, Menu = NavigationMenu.Sidebar, Placement = Dock.Left, Width = 200 });
                return WidthPicker(shell, 320, 600, 900);
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    private static NavigationLayout Rail(double minWidth, bool right = false) => new()
    {
        MinWidth = minWidth,
        Menu = NavigationMenu.Rail,
        Placement = right ? Dock.Right : Dock.Left,
        Width = 72,
        ExpandedWidth = 186,
        IsFloating = right,
        ShowExpandButton = true,
        ExpansionMode = right ? SplitViewDisplayMode.Overlay : SplitViewDisplayMode.Inline
    };

    private static void AddWorkspace(AppShell shell, RecipeId id)
    {
        var hint = id switch
        {
            RecipeId.Rail => Pick("Раскройте меню слева, чтобы увидеть подписи разделов.",
                "Open the menu on the left to see section names."),
            RecipeId.RightRail => Pick("Раскройте меню справа. Ширина страницы сохранится.",
                "Expand the menu on the right. The page keeps its width."),
            RecipeId.Brand => Pick("Смените тему и выберите другой раздел.",
                "Switch themes and select another section."),
            _ => Pick("Выберите ширину над меню или измените размер окна.",
                "Choose a width above the menu or resize the window.")
        };
        var body = Column(Label(Pick("Рабочий день", "Workday"), 21), Label(hint),
            new CheckBox { Content = Pick("Проверить макеты", "Review layouts") },
            new CheckBox { Content = Pick("Согласовать смету", "Approve budget") },
            new CheckBox { Content = Pick("Назначить встречу", "Schedule meeting") });
        AddSection(shell, "tasks", Pick("Задачи", "Tasks"), body).Icon =
            Symbol("M3,5 L7,9 13,2 M3,15 L7,19 13,12 M15,7 H22 M15,17 H22");
        AddSection(shell, "mail", Pick("Почта", "Mail"),
                Column(Label(Pick("Входящие", "Inbox"), 21),
                    Label(Pick("Ирина  ·  Смета готова", "Irina  ·  Estimate ready")),
                    Label(Pick("Олег  ·  Встреча в 15:00", "Oleg  ·  Meeting at 15:00"))))
            .Icon = Symbol("M2,5 H22 V19 H2 Z M2,5 L12,13 22,5");
        AddSection(shell, "files", Pick("Файлы", "Files"),
                Column(Label(Pick("Файлы", "Files"), 21), Label(Pick("План проекта.pdf", "Project plan.pdf")),
                    Label(Pick("Смета.xlsx", "Estimate.xlsx"))))
            .Icon = Symbol("M2,5 H9 L12,8 H22 V20 H2 Z");
    }

    private static global::Avalonia.Controls.Shapes.Path Symbol(string path) => new()
    {
        Data = Geometry.Parse(path),
        Stroke = Brush.Parse("#4F46D9"),
        StrokeThickness = 1.8,
        Stretch = Stretch.Uniform,
        Width = 20,
        Height = 20
    };

    private static Control Projects(AppShell shell)
    {
        var projects = new ShellNavigationView
        {
            Menu = NavigationMenu.Tabs,
            Placement = Dock.Top,
            Items =
                { new TabItem { Header = Pick("Атлас", "Atlas") }, new TabItem { Header = Pick("Орион", "Orion") } },
            SelectedIndex = 0
        };
        shell.Header = projects;
        shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Tabs, Placement = Dock.Bottom });
        var calendar = Label("");
        var tasks = Label("");

        void Update()
        {
            calendar.Text = projects.SelectedIndex == 0
                ? Pick("Атлас  ·  Встреча в 10:30", "Atlas  ·  Meeting at 10:30")
                : Pick("Орион  ·  Демонстрация в 15:00", "Orion  ·  Demo at 15:00");
            tasks.Text = projects.SelectedIndex == 0
                ? Pick("Атлас  ·  Отправить смету", "Atlas  ·  Send estimate")
                : Pick("Орион  ·  Обновить макет", "Orion  ·  Update layout");
        }

        projects.SelectionChanged += (_, _) => Update();
        Update();
        AddSection(shell, "calendar", Pick("Календарь", "Calendar"),
            Column(Label(Pick("Сегодня", "Today"), 21), calendar));
        AddSection(shell, "tasks", Pick("Задачи", "Tasks"), Column(Label(Pick("До пятницы", "Due Friday"), 21), tasks));
        return shell;
    }

    private static Control Tree(AppShell shell)
    {
        var office = new SectionGroup { Header = Pick("Офис", "Office") };
        var reports = new SectionGroup { Header = Pick("Отчёты", "Reports"), Parent = office };
        shell.NavigationLayouts.Add(new NavigationLayout
            { Menu = NavigationMenu.Tree, Placement = Dock.Left, Width = 158 });
        AddSection(shell, "home", Pick("Обзор", "Overview"),
            Column(Label(Pick("Обзор", "Overview"), 19),
                Label(Pick("Откройте ветку «Офис» или перейдите сразу к продажам.",
                    "Expand Office or jump straight to Sales."))));
        AddSection(shell, "sales", Pick("Продажи", "Sales"),
                Column(Label(Pick("Продажи", "Sales"), 19), Label(Pick("За месяц", "This month")),
                    Label("248 000 ₽", 20)))
            .Group = reports;
        AddSection(shell, "costs", Pick("Затраты", "Costs"),
                Column(Label(Pick("Затраты", "Costs"), 19), Label(Pick("За месяц", "This month")),
                    Label("96 000 ₽", 20)))
            .Group = reports;
        AddSection(shell, "team", Pick("Команда", "Team"),
            Column(Label(Pick("Команда", "Team"), 19), Label(Pick("12 участников", "12 members")))).Group = office;
        var direct = new Button
            { Content = Pick("Перейти по Id · sales", "Select by ID · sales"), Margin = new Thickness(10) };
        direct.Click += async (_, _) => await shell.ShellNavigation.SelectSectionAsync(new ShellSectionId("sales"));
        shell.Header = direct;
        return shell;
    }

    private static void Catalog(AppShell shell)
    {
        var details = new Button { Content = Pick("Открыть товар", "Open product"), Classes = { "primary" } };
        details.Click += async (_, _) =>
        {
            var back = new Button { Content = Pick("В каталог", "Back to catalog") };
            back.Click += async (_, _) => await shell.ShellNavigation.GoBackAsync();
            var card = Page(Pick("Товар № 17", "Item 17"), Column(Label(Pick("Рюкзак № 17", "Backpack 17"), 21),
                Label(Pick("Объём 24 л   ·   4 800 ₽", "Capacity 24 L   ·   ₽4,800")),
                Label(Pick("Смените ширину меню и вернитесь к списку.",
                    "Change the menu width and return to the list.")), back));
            await shell.ShellNavigation.PushAsync(new ShellPageRequest(card));
        };
        AddSection(shell, "catalog", Pick("Каталог", "Catalog"),
                Column(Label(Pick("Каталог", "Catalog"), 21), Label(Pick("Рюкзак № 17", "Backpack 17")), details))
            .Icon = Symbol("M2,2 H10 V10 H2 Z M14,2 H22 V10 H14 Z M2,14 H10 V22 H2 Z M14,14 H22 V22 H14 Z");
        AddSection(shell, "orders", Pick("Заказы", "Orders"),
                Column(Label(Pick("Заказы", "Orders"), 21), Label(Pick("Нет активных заказов", "No active orders"))))
            .Icon = Symbol("M2,3 H5 L8,16 H19 L22,7 H6 M9,20 H11 M17,20 H19");
    }

    private static FuncDataTemplate<AppShell> CustomBar() => new((_, _) => new Border
    {
        Background = Brush.Parse("#EEF1FF"),
        CornerRadius = new CornerRadius(18),
        Padding = new Thickness(6),
        Child = new NavigationItemsPresenter { Spacing = 4 }
    });

    private static Control Overflow(AppShell shell)
    {
        shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Bar, Placement = Dock.Bottom, MenuTemplate = CustomBar()
        });
        string[] names =
        [
            Pick("Лента", "Feed"), Pick("Задачи", "Tasks"), Pick("Почта", "Mail"), Pick("Проекты", "Projects"),
            Pick("Счета", "Billing"), Pick("Команда", "Team"), Pick("Файлы", "Files"), Pick("Архив", "Archive"),
            Pick("Профиль", "Profile")
        ];
        for (var index = 0; index < names.Length; index++)
        {
            var title = names[index];
            AddSection(shell, $"item-{index}", title, Column(Label(title, 21),
                Label(Pick($"Раздел {index + 1} из {names.Length}", $"Section {index + 1} of {names.Length}")),
                Label(Pick("Откройте «Ещё» и выберите другой раздел.", "Open More to choose another section."))));
        }

        shell.MaxWidth = 340;
        return WidthPicker(shell, 300, 480);
    }

    private static Control Palette(AppShell shell)
    {
        var scope = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = shell };
        scope.Resources.ThemeDictionaries[ThemeVariant.Light] = new ResourceDictionary
        {
            ["Shell.Accent"] = Brush.Parse("#4F46D9"),
            ["Shell.Selected"] = Brush.Parse("#E5E7FF")
        };
        scope.Resources.ThemeDictionaries[ThemeVariant.Dark] = new ResourceDictionary
        {
            ["Shell.Accent"] = Brush.Parse("#99F0CE"),
            ["Shell.Selected"] = Brush.Parse("#184F46")
        };
        shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar, Placement = Dock.Bottom });
        var toggle = new CheckBox { Content = Pick("Тёмное меню", "Dark menu"), Margin = new Thickness(16, 8) };
        toggle.IsCheckedChanged += (_, _) =>
            scope.RequestedThemeVariant = toggle.IsChecked == true ? ThemeVariant.Dark : ThemeVariant.Light;
        DockPanel.SetDock(toggle, Dock.Top);
        return new DockPanel { Children = { toggle, scope } };
    }
}
