namespace AppShell.Avalonia.SampleApp.Examples.NavigationLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class SectionLab : NavigationLab
{
    internal SectionLab(RecipeId id)
    {
        switch (id)
        {
            case RecipeId.Minimal:
                AddSection("orders", Pick("Заказы", "Orders"), Page(Pick("Заказы", "Orders"),
                    Note(Pick("Откройте заказ и переключитесь в настройки.", "Open an order and switch to Settings.")),
                    ActionButton(Pick("Открыть заказ № 42", "Open order #42"), () =>
                            Open(Page(Pick("Заказ № 42", "Order #42"),
                                Note(Pick("Самовывоз · 3 позиции · 4 800 ₽", "Pickup · 3 items · ₽4,800")),
                                Note(Pick("Откройте «Настройки» в меню и вернитесь в «Заказы».",
                                    "Select Settings in the menu, then return to Orders.")),
                                Back())),
                        true)));
                AddSettings("orders");
                Status.Text = Pick("Вернитесь в «Заказы». Карточка останется открытой.",
                    "Return to Orders. The order will still be open.");
                break;

            case RecipeId.Fullscreen:
                AddSection("plans", Pick("Чертежи", "Drawings"), Page(Pick("Библиотека", "Library"),
                    Note(Pick("План первого этажа · лист 1 из 3", "Ground floor plan · sheet 1 of 3")),
                    ActionButton(Pick("Открыть без меню", "Open without menu"), ShowPlan, true)));
                AddSettings("plans");
                Status.Text = Pick("В режиме просмотра меню оболочки скрыто.",
                    "The shell menu is hidden in the viewer.");
                break;

            case RecipeId.Lazy:
                AddSection("home", Pick("Обзор", "Overview"),
                    Page(Pick("Обзор", "Overview"),
                        Note(Pick("Выберите «Отчёты», чтобы загрузить данные.", "Select Reports to load the data.")),
                        Note(Pick("При повторном выборе раздел откроется сразу. Сравните счётчик загрузок.",
                            "Reopen Reports to check that the load count stays at one."))));
                Shell.Items.Add(new ShellSection
                {
                    Id = "reports", PageTransition = null, Header = Pick("Отчёты", "Reports"),
                    RootPageRequest = new ShellPageRequest(LoadReportsAsync)
                });
                Status.Text = Pick("Загрузок отчёта · 0", "Report loads · 0");
                break;

            case RecipeId.SectionReturn:
                AddSection("requests", Pick("Заявка", "Request"), Page(Pick("Заявка", "Request"),
                    Note(Pick("Измените название заявки и настройте подпись в другом разделе.",
                        "Edit the request title, then set up a signature in another section.")),
                    new TextBox { Text = Pick("Заявка на оборудование", "Equipment request") },
                    ActionButton(Pick("Настроить подпись", "Set up signature"), SignatureAsync, true)));
                AddSettings("requests");
                Status.Text = Pick("Нажмите «Назад» дважды, чтобы вернуться к заявке.",
                    "Press Back twice to return to the request.");
                break;

            default:
                AddSection("inbox", Pick("Входящие", "Inbox"), Page(Pick("Почта", "Mail"),
                    Note(Pick("Дизайн проекта · Анна прислала новые макеты", "Project design · Anna sent new mockups")),
                    ActionButton(Pick("Открыть письмо", "Open message"), () =>
                        Open(Page(Pick("Дизайн проекта", "Project design"),
                            Note(Pick("Макеты готовы к обсуждению.", "The mockups are ready for review.")),
                            ActionButton(Pick("К настройкам", "Go to settings"),
                                () => Nav.SelectSectionAsync(new ShellSectionId("settings")), true),
                            Back())), true)));
                AddSection("settings", Pick("Настройки", "Settings"), Page(Pick("Настройки", "Settings"),
                    Note(Pick("Откройте уведомления и измените выбор. Затем вернитесь к письму.",
                        "Open Notifications and change the checkbox. Then return to the message.")),
                    ActionButton(Pick("Уведомления", "Notifications"), () =>
                        Open(Page(Pick("Уведомления", "Notifications"),
                            new CheckBox { Content = Pick("Письма", "Messages"), IsChecked = true },
                            ActionButton(Pick("К письму", "Back to message"),
                                () => Nav.SelectSectionAsync(new ShellSectionId("inbox")), true), Back())), true)));
                Status.Text = Pick("Откройте письмо и уведомления. Каждый раздел запомнит свою страницу.",
                    "Open the message and notification settings. Each section remembers its own page.");
                break;
        }
    }

    private int _loads;

    private void AddSettings(string origin) => AddSection("settings", Pick("Настройки", "Settings"),
        Page(Pick("Настройки", "Settings"),
            new CheckBox { Content = Pick("Уведомления", "Notifications"), IsChecked = true },
            ActionButton(Pick("Назад", "Back"), async () =>
            {
                if (origin == "requests" && Nav.CanGoBack)
                    await Nav.GoBackAsync();
                else
                    await Nav.SelectSectionAsync(new ShellSectionId(origin));
            })));

    private Task SignatureAsync() => Nav.PushAsync(new ShellPageRequest(Page(Pick("Подпись", "Signature"),
        Note(Pick("Вы в разделе настроек. Сначала вернитесь к его началу.",
            "You are in Settings. Go back to its first page.")),
        new TextBox { Text = Pick("Анна Петрова", "Anna Petrova") }, Back()))
    {
        Options = new PageOptions
        {
            Section = new ShellSectionId("settings"),
            ReturnToPreviousSectionOnBack = true
        }
    });

    private async ValueTask<ShellPageContent> LoadReportsAsync(CancellationToken token)
    {
        Status.Text = Pick("Готовим отчёт…", "Preparing report…");
        await Task.Delay(500, token);
        Status.Text = Pick("Загрузок отчёта ·", "Report loads ·") + $" {++_loads}";
        return new ShellPageContent(Page(Pick("Продажи", "Sales"),
            Note(Pick("За ноябрь · 148 заказов", "November · 148 orders")),
            Note(Pick("Переключите раздел и вернитесь к отчёту.", "Switch sections and return to the report."))));
    }

    private Task ShowPlan()
    {
        var plan = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,*"), Height = 122 };
        foreach (var room in new[]
                     { Pick("Зал · 36 м²", "Living room · 36 m²"), Pick("Кухня · 18 м²", "Kitchen · 18 m²") })
        {
            var tile = new Border
            {
                BorderThickness = new global::Avalonia.Thickness(2),
                BorderBrush = global::Avalonia.Media.Brush.Parse("#535AC6"),
                Child = new TextBlock
                {
                    Text = room, HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center
                }
            };
            Grid.SetColumn(tile, plan.Children.Count);
            plan.Children.Add(tile);
        }

        var viewer = Page(Pick("Первый этаж", "Ground floor"), plan, Back());
        AppShell.SetIsNavigationVisible(viewer, false);
        AppShell.SetIsHeaderVisible(viewer, false);
        AppShell.SetIsFooterVisible(viewer, false);
        NavigationPage.SetHasNavigationBar(viewer, false);
        return Open(viewer);
    }
}
