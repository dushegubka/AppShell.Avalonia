namespace AppShell.Avalonia.SampleApp.Examples.Expert.AccountIsolation;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using Microsoft.Extensions.DependencyInjection;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class AccountIsolationDemo : UserControl
{
    private readonly List<AsyncServiceScope> _scopes = [];
    private ServiceProvider? _services;

    internal AccountIsolationDemo()
    {
        AttachedToVisualTree += (_, _) => Start();
        DetachedFromVisualTree += async (_, _) =>
        {
            var scopes = _scopes.ToArray();
            _scopes.Clear();
            var provider = _services;
            _services = null;
            Content = null;
            foreach (var scope in scopes)
            {
                await scope.DisposeAsync();
            }

            if (provider is not null)
            {
                await provider.DisposeAsync();
            }
        };
    }

    private void Start()
    {
        var registrations = new ServiceCollection();
        registrations.AddAppShellSession();
        registrations.AddScoped<AccountMailbox>();
        _services = registrations.BuildServiceProvider(validateScopes: true);

        var first = Pick("Анна", "Anna");
        var second = Pick("Борис", "Boris");
        var anna = CreateWorkspace(_services, first);
        var boris = CreateWorkspace(_services, second);
        var annaButton = new Button { Content = first };
        var borisButton = new Button { Content = second };
        var accounts = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };
        Grid.SetColumn(borisButton, 1);
        foreach (var button in new[] { annaButton, borisButton })
        {
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            accounts.Children.Add(button);
        }

        void Switch(bool showAnna)
        {
            anna.IsVisible = showAnna;
            boris.IsVisible = !showAnna;
            annaButton.Classes.Set("primary", showAnna);
            borisButton.Classes.Set("primary", !showAnna);
        }

        annaButton.Click += (_, _) => Switch(true);
        borisButton.Click += (_, _) => Switch(false);
        Switch(true);
        var header = new StackPanel
        {
            Spacing = 8,
            Margin = new Thickness(14, 12, 14, 4),
            Children =
            {
                accounts,
                Label(Pick("Откройте черновик, введите текст и нажмите «Уведомить». Смените аккаунт и вернитесь.",
                    "Open a draft, type a note and click Notify. Switch accounts and come back."))
            }
        };
        var workspaces = new Grid { Children = { anna, boris } };
        Grid.SetRow(workspaces, 1);
        Content = new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Light,
            Child = new Grid
            {
                Background = Brushes.White,
                ClipToBounds = true,
                RowDefinitions = new RowDefinitions("Auto,*"),
                Children = { header, workspaces }
            }
        };
    }

    private AppShellOverlayHost CreateWorkspace(ServiceProvider services, string name)
    {
        var scope = services.CreateAsyncScope();
        _scopes.Add(scope);
        var session = scope.ServiceProvider.GetRequiredService<AppShellSession>();
        var mailbox = scope.ServiceProvider.GetRequiredService<AccountMailbox>();
        var inbox = Inbox(name, session);
        var section = new ShellSection { Id = "inbox", Header = name, Content = inbox, PageTransition = null };
        NavigationPage.SetHasNavigationBar(section, false);
        Shell.SetIsNavigationVisible(section, false);
        var shell = new Shell
        {
            IsAdaptive = false,
            HandleSystemBack = false,
            PageTransition = null,
            Session = session,
            Items = { section },
            SelectedIndex = 0
        };

        string Count() => name + " · " + Pick("Отправлено", "Sent") + $" {mailbox.Sent}";

        var counter = Label(Count());
        counter.VerticalAlignment = VerticalAlignment.Center;
        var notify = new Button { Content = Pick("Уведомить", "Notify") };
        notify.Click += (_, _) =>
        {
            mailbox.SendReminder(Pick("Напоминание для ", "Reminder for ") + name);
            counter.Text = Count();
        };
        Grid.SetColumn(notify, 1);
        var toolbar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Margin = new Thickness(14, 4, 14, 0),
            ColumnSpacing = 6,
            Children = { counter, notify }
        };
        Grid.SetRow(shell, 1);
        var host = new AppShellOverlayHost
        {
            Session = session,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            MaxVisibleToasts = 1,
            ClipToBounds = true,
            Content = new Grid
            {
                RowDefinitions = new RowDefinitions("Auto,*"),
                Children = { toolbar, shell }
            }
        };
        host.Resources["AppShell.Overlay.ConfirmLabel"] = Pick("Удалить", "Discard");
        host.Resources["AppShell.Overlay.CancelLabel"] = Pick("Отмена", "Cancel");
        return host;
    }

    private static ContentPage Inbox(string name, AppShellSession session)
    {
        var pin = new Button { Content = Pick("Закрепить", "Pin") };
        var pinned = false;
        var subject = Label(Pick("План встречи", "Meeting agenda"));
        pin.Click += (_, _) =>
        {
            pinned = !pinned;
            subject.Text = pinned
                ? Pick("Закреплено · План встречи", "Pinned · Meeting agenda")
                : Pick("План встречи", "Meeting agenda");
            pin.Content = pinned ? Pick("Открепить", "Unpin") : Pick("Закрепить", "Pin");
        };
        var open = new Button { Content = Pick("Открыть черновик", "Open draft") };
        open.Classes.Add("primary");
        open.Click += async (_, _) =>
        {
            open.IsEnabled = false;
            try
            {
                await session.Navigation.PushAsync(new ShellPageRequest(Draft(name, session)));
            }
            finally
            {
                open.IsEnabled = true;
            }
        };
        return Page(name + " · " + Pick("Входящие", "Inbox"),
            subject,
            pin, open);
    }

    private static ContentPage Draft(string name, AppShellSession session)
    {
        var text = new TextBox
        {
            PlaceholderText = Pick("Текст сообщения", "Message text"),
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            MinHeight = 68,
            MaxHeight = 110
        };
        var discard = new Button { Content = Pick("Удалить черновик", "Discard draft") };
        discard.Click += async (_, _) =>
        {
            discard.IsEnabled = false;
            try
            {
                if (await session.Dialogs.ConfirmAsync(Pick("Удалить этот черновик?", "Discard this draft?")))
                {
                    await session.Navigation.GoBackAsync();
                }
            }
            finally
            {
                discard.IsEnabled = true;
            }
        };
        return Page(name + " · " + Pick("Черновик", "Draft"), text, discard);
    }

    private static ContentPage Page(string title, params Control[] children)
    {
        var heading = Label(title);
        heading.FontSize = 19;
        heading.FontWeight = FontWeight.SemiBold;
        var body = new StackPanel { Margin = new Thickness(14, 10, 14, 70), Spacing = 10, Children = { heading } };
        foreach (var child in children)
        {
            body.Children.Add(child);
        }

        var page = new ContentPage { Header = title, Content = new ScrollViewer { Content = body } };
        NavigationPage.SetHasNavigationBar(page, false);
        Shell.SetIsNavigationVisible(page, false);
        return page;
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#36425F")
    };
}
