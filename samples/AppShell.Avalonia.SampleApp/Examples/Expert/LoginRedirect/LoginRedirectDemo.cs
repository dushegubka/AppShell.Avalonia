namespace AppShell.Avalonia.SampleApp.Examples.Expert.LoginRedirect;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class LoginRedirectDemo : UserControl, IAsyncDisposable
{
    private readonly AppShellSession _session = new();
    private readonly INavigator _nav;
    private readonly StackPanel _links = new() { Spacing = 10 };
    private readonly TextBlock _status = Label(Pick("Гость", "Guest"));
    private bool _signedIn;

    internal LoginRedirectDemo()
    {
        _nav = _session.Navigation;
        _nav.Links.MapRoute("/orders/{id:int}", (values, token) =>
            ShowOrderAsync(values.Get<int>("id"), values.Get("tab"), token));
        _nav.Links.Intercept = InterceptAsync;

        _links.Children.Add(Heading(Pick("Ссылки на заказы", "Order links")));
        _links.Children.Add(Label(Pick(
            "Откройте ссылку и откажитесь от входа. Затем выберите другую ссылку и войдите. Проверьте номер заказа и вкладку.",
            "Open a link and decline sign-in. Then choose the other link and sign in. Check the order number and tab.")));
        AddLink(42, "delivery", Pick("Доставка", "Delivery"));
        AddLink(84, "payments", Pick("Платежи", "Payments"));

        var home = new ContentPage { Content = new ScrollViewer { Content = _links } };
        NavigationPage.SetHasNavigationBar(home, false);
        AppShell.SetIsNavigationVisible(home, false);
        var section = new ShellSection
        {
            Id = "orders",
            Header = Pick("Заказы", "Orders"),
            Content = home,
            PageTransition = null
        };
        NavigationPage.SetHasNavigationBar(section, false);
        AppShell.SetIsNavigationVisible(section, false);
        var shell = new AppShell
        {
            Session = _session,
            HandleSystemBack = false,
            IsAdaptive = false,
            PageTransition = null,
            Items = { section },
            SelectedIndex = 0
        };

        _status.Foreground = Brush.Parse("#3730A3");
        var footer = new Border
        {
            Background = Brush.Parse("#EEF2FF"),
            Padding = new Thickness(14, 10),
            Child = _status
        };
        Grid.SetRow(footer, 1);
        Content = new Grid
        {
            Background = Brushes.White,
            RowDefinitions = new RowDefinitions("*,Auto"),
            Children = { shell, footer }
        };
        _links.Margin = new Thickness(16);
    }

    private void AddLink(int id, string tab, string caption)
    {
        var link = new Uri($"/orders/{id}?tab={tab}", UriKind.Relative);
        _links.Children.Add(new Border
        {
            Background = Brush.Parse("#F5F6FF"),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    Label(caption),
                    Label(link.OriginalString),
                    Action(Pick($"Открыть заказ № {id}", $"Open order #{id}"), () => OpenAsync(link), true)
                }
            }
        });
    }

    private async Task OpenAsync(Uri link)
    {
        _links.IsEnabled = false;
        try
        {
            var result = await _nav.Links.OpenDetailedAsync(link);
            _status.Text = result.Status switch
            {
                DeepLinkStatus.Opened => Pick("Заказ открыт · Opened", "Order opened · Opened"),
                DeepLinkStatus.Rejected => Pick("Вход отменён · Rejected", "Sign-in declined · Rejected"),
                _ => Pick($"Переход не выполнен · {result.Status}", $"Navigation failed · {result.Status}")
            };
        }
        finally
        {
            _links.IsEnabled = true;
        }
    }

    private async ValueTask<DeepLinkDecision> InterceptAsync(DeepLinkMatch match, CancellationToken token)
    {
        if (_signedIn)
        {
            return DeepLinkDecision.Allow;
        }

        _status.Text = Pick("Ссылка ожидает решения", "Link awaiting a decision");
        var answer = await _nav.PushForResultAsync<Uri, bool>(match.Uri, LoginPage, token);
        _signedIn = answer is ShellPageResult<bool>.Completed { Value: true };
        return _signedIn ? DeepLinkDecision.Allow : DeepLinkDecision.Reject;
    }

    private ShellPageContent LoginPage(PageContext<Uri, bool> context) =>
        new(Page(Heading(Pick("Вход в профиль", "Account sign-in")),
            Label(Pick("Чтобы открыть эту ссылку, войдите в локальный демопрофиль. Пароль не нужен.",
                "Sign in to a local demo profile to open this link. No password is needed.")),
            Label(context.Input.OriginalString),
            Action(Pick("Войти локально", "Sign in locally"), () => context.CompleteAsync(true), true),
            Action(Pick("Отказаться", "Decline"), context.CancelAsync)));

    private Task<NavigationResult> ShowOrderAsync(int id, string tab, CancellationToken token)
    {
        var title = Pick($"Заказ № {id}", $"Order #{id}");
        var delivery = tab == "delivery";
        var view = Page(Heading(title),
            Label(delivery ? Pick("Доставка", "Delivery") : Pick("Платежи", "Payments")),
            Label(delivery ? Pick("Посылка в пути", "Parcel in transit") : Pick("Оплата получена", "Payment received")),
            Label(Pick(
                "Вернитесь к ссылкам, чтобы открыть другой заказ без повторного входа. После выхода вход потребуется снова.",
                "Go back to open another order without signing in again. Sign out to require sign-in on the next link.")),
            Action(Pick("К ссылкам", "Back to links"), () => ReturnAsync(false), true),
            Action(Pick("Выйти", "Sign out"), () => ReturnAsync(true)));
        return _nav.PushAsync(new ShellPageRequest(view, title), cancellationToken: token);
    }

    private async Task ReturnAsync(bool signOut)
    {
        if (await _nav.GoBackAsync() != NavigationResult.Completed)
        {
            return;
        }

        if (signOut)
        {
            _signedIn = false;
        }

        _status.Text = _signedIn
            ? Pick("Вход выполнен · выберите другой заказ", "Signed in · choose another order")
            : Pick("Гость · для следующей ссылки потребуется вход", "Guest · sign-in required for the next link");
    }

    private static ScrollViewer Page(params Control[] items)
    {
        var body = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        foreach (var item in items)
        {
            body.Children.Add(item);
        }

        return new ScrollViewer { Content = body };
    }

    private Button Action(string caption, Func<Task> execute, bool primary = false)
    {
        var button = new Button { Content = caption, MinHeight = 38 };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try
            {
                await execute();
            }
            catch (OperationCanceledException)
            {
                _status.Text = Pick("Переход отменён", "Navigation cancelled");
            }
            catch (Exception)
            {
                _status.Text = Pick("Не удалось открыть страницу. Повторите переход.",
                    "Could not open the page. Try again.");
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }

    private static TextBlock Heading(string title) => new()
    {
        Text = title,
        FontSize = 20,
        FontWeight = FontWeight.SemiBold,
        Foreground = Brush.Parse("#3730A3"),
        TextWrapping = TextWrapping.Wrap
    };

    private static TextBlock Label(string text) => new()
    {
        Text = text,
        Foreground = Brush.Parse("#475569"),
        TextWrapping = TextWrapping.Wrap
    };

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
