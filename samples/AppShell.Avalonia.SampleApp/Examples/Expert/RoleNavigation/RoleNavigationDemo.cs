namespace AppShell.Avalonia.SampleApp.Examples.Expert.RoleNavigation;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class RoleNavigationDemo : UserControl, IAsyncDisposable
{
    private const string PaymentPath = "/payroll/42";
    private readonly AppShellSession _session = new();
    private readonly AppShell _shell = new() { HandleSystemBack = false, Background = Brushes.White };
    private readonly Button _switch;
    private readonly TextBlock _role = Label("", 17);
    private readonly TextBlock _status = Label("");
    private readonly TextBlock _overview = Label("");
    private readonly WrapPanel _shortcuts = new();
    private bool _analyst;


    internal RoleNavigationDemo()
    {
        _shell.Session = _session;
        _shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Tabs, Placement = Dock.Bottom });
        _shell.Items.Add(Section("overview", Pick("Обзор", "Overview"),
            Label(Pick("Объявления", "Public bulletin"), 20),
            Label(Pick("На этой неделе офис открыт до 19:00.", "The office is open until 19:00 this week.")),
            _overview, _shortcuts));
        _shell.SelectedIndex = 0;

        var links = _session.Navigation.Links;
        links.MapRoute(PaymentPath, (_, token) => OpenPaymentAsync(token));
        links.Intercept = (_, _) => ValueTask.FromResult(_analyst ? DeepLinkDecision.Allow : DeepLinkDecision.Reject);

        _switch = ActionButton("", SwitchRoleAsync);
        _switch.Classes.Add("primary");
        var toolbar = new WrapPanel
        {
            Children =
            {
                _switch,
                ActionButton(Pick("Открыть /payroll/42", "Open /payroll/42"), OpenLinkAsync),
                ActionButton(Pick("Назад", "Back"), BackAsync)
            }
        };
        var header = new Border
        {
            Background = Brush.Parse("#EEF1FF"),
            Padding = new Thickness(14, 10),
            Child = new StackPanel { Spacing = 6, Children = { _role, toolbar, _status } }
        };
        DockPanel.SetDock(header, Dock.Top);
        Content = new DockPanel { Children = { header, _shell } };
        UpdateRole();
        _status.Text = Pick("Откройте ссылку как гость, затем повторите в роли аналитика.",
            "Try the link as a guest, then try it again as an analyst.");
    }

    private async Task SwitchRoleAsync()
    {
        if (_analyst)
        {
            await RevokeAsync();
            return;
        }

        _shell.Items.Add(Section("payroll", Pick("Выплаты", "Payroll"),
            Label(Pick("Ведомость за май", "May payroll"), 20),
            Label(Pick("К выплате сегодня · 1 запись", "Due today · 1 record")),
            ActionButton(Pick("Выплата № 42", "Payment #42"), OpenLinkAsync)));
        _shell.Items.Add(Section("audit", Pick("Аудит", "Audit"),
            Label(Pick("Журнал проверок", "Review log"), 20),
            Label(Pick("09:15   Выплата № 42 проверена", "09:15   Payment #42 reviewed")),
            Label(Pick("10:30   Ведомость подписана", "10:30   Payroll approved"))));
        _analyst = true;
        UpdateRole();
        _status.Text = Pick("Доступ открыт. Откройте выплату по ссылке или через меню.",
            "Access granted. Open the payment via the link or the menu.");
    }

    private async Task RevokeAsync()
    {
        _analyst = false;
        var navigation = _session.Navigation;
        var selected = await navigation.SelectSectionAsync(new ShellSectionId("overview"));
        if (selected != NavigationResult.Completed)
        {
            _analyst = true;
            _status.Text = Pick("Не удалось вернуться в обзор. Повторите смену роли.",
                "Could not return to Overview. Try switching roles again.");
            return;
        }

        var restricted = _shell.Items.OfType<ShellSection>().Where(section => section.Id != "overview").ToArray();
        foreach (var section in restricted)
        {
            var reset = await navigation.ResetSectionAsync(new ShellSectionId(section.Id!));
            if (reset != NavigationResult.Completed)
            {
                _analyst = true;
                _status.Text = Pick("Не удалось закрыть раздел. Повторите смену роли.",
                    "Could not close the section. Try switching roles again.");
                return;
            }
        }

        foreach (var section in restricted)
            _shell.Items.Remove(section);
        UpdateRole();
        _status.Text = Pick("Закрытые разделы и страницы удалены. Попробуйте «Назад» и ссылку.",
            "Restricted sections and pages removed. Try Back and the link.");
    }

    private void UpdateRole()
    {
        _role.Text = _analyst ? Pick("Роль: аналитик", "Role: Analyst") : Pick("Роль: гость", "Role: Guest");
        _switch.Content = _analyst ? Pick("Стать гостем", "Become guest") : Pick("Стать аналитиком", "Become analyst");
        _overview.Text = _analyst
            ? Pick("Откройте выплату и станьте гостем, пока карточка на экране.",
                "Open a payment and switch to Guest while the details are visible.")
            : Pick("Гостю доступен только обзор. Для выплат и аудита нужна роль аналитика.",
                "Guests can only see Overview. Payroll and Audit require the analyst role.");
        _shortcuts.Children.Clear();
        if (_analyst)
        {
            _shortcuts.Children.Add(ActionButton(Pick("Открыть выплаты", "Open payroll"),
                () => SelectAsync("payroll")));
            _shortcuts.Children.Add(ActionButton(Pick("Открыть аудит", "Open audit"), () => SelectAsync("audit")));
        }
    }

    private async Task SelectAsync(string id)
    {
        if (_analyst && await _session.Navigation.SelectSectionAsync(new ShellSectionId(id)) ==
            NavigationResult.Completed)
            _status.Text = Pick("Выберите раздел в меню или измените роль.", "Choose another section or switch roles.");
    }

    private async Task OpenLinkAsync()
    {
        var link = new Uri(PaymentPath, UriKind.Relative);
        var result = await _session.Navigation.Links.OpenDetailedAsync(link);
        _status.Text = result.Status switch
        {
            DeepLinkStatus.Opened => Pick("Выплата открыта. Смените роль, чтобы проверить отзыв прав.",
                "Payment opened. Switch roles to test revocation."),
            DeepLinkStatus.Rejected => Pick("Ссылка заблокирована. Нужна роль аналитика.",
                "Link blocked. The analyst role is required."),
            _ => Pick("Не удалось открыть выплату. Повторите переход.", "Could not open the payment. Try again.")
        };
    }

    private Task<NavigationResult> OpenPaymentAsync(CancellationToken token)
    {
        var title = Pick("Выплата № 42", "Payment #42");
        var page = Page(title, Label(title, 20), Label(Pick("Мира Чен", "Mira Chen"), 18),
            Label(Pick("К выплате   ·   3 200 ₽", "Amount due   ·   ₽3,200")),
            Label(Pick("Станьте гостем. Выплата исчезнет вместе с разделом.",
                "Become a guest. The payment and its section will disappear.")));
        var request = new ShellPageRequest(page)
        {
            Options = PageOptions.ReuseExisting(PaymentPath) with { Section = new ShellSectionId("payroll") }
        };
        return _session.Navigation.PushAsync(request, token);
    }

    private async Task BackAsync()
    {
        var result = await _session.Navigation.GoBackAsync();
        _status.Text = result == NavigationResult.NoHistory
            ? Pick("Предыдущей страницы нет.", "No previous page.")
            : Pick("Открыт предыдущий экран.", "Returned to the previous page.");
    }

    private Button ActionButton(string caption, Func<Task> action)
    {
        var button = new Button { Content = caption, Margin = new Thickness(0, 0, 6, 4) };
        button.Click += async (_, _) =>
        {
            IsEnabled = false;
            try
            {
                await action();
            }
            finally
            {
                IsEnabled = true;
            }
        };
        return button;
    }

    private static ShellSection Section(string id, string title, params Control[] children)
    {
        var section = new ShellSection
            { Id = id, Header = title, Content = Page(title, children), PageTransition = null };
        NavigationPage.SetHasNavigationBar(section, false);
        return section;
    }

    private static ContentPage Page(string title, params Control[] children)
    {
        var body = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        foreach (var child in children)
            body.Children.Add(child);
        var page = new ContentPage { Header = title, Content = new ScrollViewer { Content = body } };
        NavigationPage.SetHasNavigationBar(page, false);
        return page;
    }

    private static TextBlock Label(string text, double size = 14) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = size > 15 ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = Brush.Parse("#27345D"),
        TextWrapping = TextWrapping.Wrap
    };

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
