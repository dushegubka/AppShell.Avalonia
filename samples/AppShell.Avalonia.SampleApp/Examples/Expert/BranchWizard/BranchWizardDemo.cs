namespace AppShell.Avalonia.SampleApp.Examples.Expert.BranchWizard;

using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Lifetimes;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class BranchWizardDemo : UserControl, IAsyncDisposable
{
    private readonly AppShellSession _session = new();
    private readonly TextBlock _error = Label(string.Empty);
    private INavigator Nav => _session.Navigation;
    private string _name = string.Empty;
    private string? _email;
    private string? _stop;

    internal BranchWizardDemo()
    {
        var section = new ShellSection { Id = "workshop", Content = Participant(), PageTransition = null };
        Shell.SetIsNavigationVisible(section, false);
        NavigationPage.SetHasNavigationBar(section, false);
        var shell = new Shell
        {
            Session = _session,
            HandleSystemBack = false,
            IsAdaptive = false,
            PageTransition = null,
            Items = { section },
            SelectedIndex = 0
        };

        _error.Foreground = Brush.Parse("#A12343");
        _error.IsVisible = false;
        Nav.Changed += (_, _) => _error.IsVisible = false;
        var grid = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Children = { shell, _error } };
        Grid.SetRow(_error, 1);
        Content = grid;
        Background = Brushes.White;
        Padding = new Thickness(12);
        MaxWidth = 610;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
    }

    public ValueTask DisposeAsync() => _session.DisposeAsync();

    private ContentPage Participant()
    {
        var name = new TextBox { PlaceholderText = Pick("Имя участника", "Participant name"), MaxLength = 60 };
        return Page(1, Pick("Имя участника", "Participant name"),
            Pick(
                "Запишитесь на фотомастерскую. Введите имя, затем выберите студию или онлайн. В сводке можно изменить формат.",
                "Book a photography workshop. Enter your name, then choose the studio or online. You can change the format at review."),
            name, Action(Pick("Далее", "Continue"), async () =>
            {
                if (string.IsNullOrWhiteSpace(name.Text))
                {
                    ShowError(Pick("Введите имя", "Enter your name"));
                    return;
                }

                _name = name.Text.Trim();
                await Push(Attendance());
            }));
    }

    private ContentPage Attendance() => Page(2, Pick("Формат участия", "Attendance"),
        Pick($"{_name}, выберите формат. При смене формата сохраняется имя, а адрес и остановка сбрасываются.",
            $"{_name}, choose a format. Switching formats keeps your name and clears the email and pickup stop."),
        Action(Pick("В студии", "In the studio"), () => ChooseFormat(false)),
        Action(Pick("Онлайн", "Online"), () => ChooseFormat(true), false));

    private async Task ChooseFormat(bool online)
    {
        if (await Nav.GetCurrentPageScopeAsync() is not { } origin)
        {
            ShowError(Pick("Вернитесь к выбору формата.", "Return to the attendance step."));
            return;
        }

        if (online)
        {
            _stop = null;
            await Push(Invitation(origin));
        }
        else
        {
            _email = null;
            await Push(Travel(origin));
        }
    }

    private ContentPage Invitation(ShellPageScope origin)
    {
        var email = new TextBox { PlaceholderText = "name@example.test", Text = _email, MaxLength = 128 };
        email.TextChanged += (_, _) => _email = email.Text;
        return Page(3, Pick("Почта для приглашения", "Invitation email"),
            Pick("Введите учебный адрес для ссылки. Для онлайн-занятия выбор транспорта пропускается.",
                "Enter a sample address for the link. Online attendance skips the travel steps."),
            email, Action(Pick("К сводке", "Review"), async () =>
            {
                var address = email.Text?.Trim() ?? string.Empty;
                var at = address.IndexOf('@');
                var dot = address.LastIndexOf('.');
                if (at < 1 || at != address.LastIndexOf('@') || dot <= at + 1 || dot == address.Length - 1 ||
                    address.Any(char.IsWhiteSpace))
                {
                    ShowError(Pick("Введите корректный адрес почты", "Enter a valid email address"));
                    return;
                }

                _email = address;
                await Push(Review(origin, 4, Pick($"Онлайн · {address}", $"Online · {address}")));
            }));
    }

    private ContentPage Travel(ShellPageScope origin) => Page(3, Pick("Дорога до студии", "Travel to the studio"),
        Pick("Выберите автобус, чтобы указать остановку. Если доберётесь сами, сразу откроется сводка.",
            "Take the shuttle to choose a pickup stop. Travelling independently takes you straight to the review."),
        Action(Pick("На автобусе", "Shuttle"), () => Push(Pickup(origin))),
        Action(Pick("Самостоятельно", "On my own"), () =>
        {
            _stop = null;
            return Push(Review(origin, 4,
                Pick("В студии · самостоятельный проезд", "In the studio · Independent travel")));
        }, false));

    private ContentPage Pickup(ShellPageScope origin)
    {
        Task Select(string stop)
        {
            _stop = stop;
            return Push(Review(origin, 5, Pick($"В студии · автобус\n{stop}", $"In the studio · Shuttle\n{stop}")));
        }

        return Page(4, Pick("Остановка", "Pickup stop"),
            _stop is null
                ? Pick("Выберите место посадки. От вокзала автобус уходит в 09:00, из центра в 09:15.",
                    "Choose a pickup. The shuttle leaves the station at 09:00 and downtown at 09:15.")
                : Pick($"Прежний выбор · {_stop}. Выберите остановку для продолжения.",
                    $"Previous choice · {_stop}. Select a stop to continue."),
            Action(Pick("От вокзала", "From the station"), () => Select(Pick("Вокзал · 09:00", "Station · 09:00"))),
            Action(Pick("Из центра", "From downtown"), () => Select(Pick("Центр · 09:15", "Downtown · 09:15")), false));
    }

    private ContentPage Review(ShellPageScope origin, int step, string details)
    {
        var summary = Pick($"Участник · {_name}\n{details}", $"Participant · {_name}\n{details}");
        return Page(step, Pick("Проверка записи", "Review booking"),
            Pick("Проверьте данные. «Назад» вернёт на один шаг, а «Изменить формат» сразу откроет выбор формата.",
                "Check your details. Back edits one step. Change format takes you directly to the attendance choice."),
            Card(summary),
            Action(Pick("Подтвердить", "Confirm"), () => Confirm(summary)),
            Action(Pick("Изменить формат", "Change format"), () => Nav.PopToAsync(origin), false));
    }

    private Task Confirm(string summary)
    {
        var receipt = Page(0, Pick("Запись подтверждена", "Booking confirmed"),
            Pick("В истории осталась только подтверждённая запись. Создайте новую, чтобы проверить другой маршрут.",
                "Only the confirmed booking remains in history. Create a new one to try a different route."),
            Card(summary), Action(Pick("Новая запись", "New booking"), Reset));
        return Nav.ReplaceStackAsync(new ShellPageRequest(receipt));
    }

    private async Task Reset()
    {
        if (await Nav.ReplaceStackAsync(new ShellPageRequest(Participant())) == NavigationResult.Completed)
        {
            _name = string.Empty;
            _email = null;
            _stop = null;
        }
    }

    private Task Push(ContentPage page) => Nav.PushAsync(new ShellPageRequest(page));

    private ContentPage Page(int step, string title, string hint, params Control[] content)
    {
        var caption = Label(step == 0
            ? Pick("Фотомастерская", "Photography workshop")
            : Pick($"Фотомастерская   /   Шаг {step}", $"Photography workshop   /   Step {step}"));
        caption.Foreground = Brush.Parse("#5146BB");
        caption.FontWeight = FontWeight.SemiBold;
        var heading = Label(title);
        heading.FontSize = 23;
        heading.FontWeight = FontWeight.SemiBold;
        var form = new StackPanel { Spacing = 12, Children = { caption, heading, Label(hint) } };
        foreach (var control in content)
        {
            form.Children.Add(control);
        }

        if (step > 1)
        {
            var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };
            var cancel = Action(Pick("Отменить", "Cancel"), Reset, false);
            Grid.SetColumn(cancel, 1);
            footer.Children.Add(Action(Pick("Назад", "Back"), () => Nav.GoBackAsync(), false));
            footer.Children.Add(cancel);
            form.Children.Add(footer);
        }

        var page = new ContentPage
        {
            Header = title,
            Content = new ScrollViewer { Content = form }
        };
        NavigationPage.SetHasNavigationBar(page, false);
        Shell.SetIsNavigationVisible(page, false);
        return page;
    }

    private static Border Card(string summary) => new()
    {
        Background = Brush.Parse("#F0EFFF"), Padding = new Thickness(14),
        CornerRadius = new CornerRadius(10), Child = Label(summary)
    };

    private static TextBlock Label(string text) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#272554"), FontSize = 15
    };

    private Button Action(string caption, Func<Task> execute, bool primary = true)
    {
        var button = new Button
        {
            Content = caption, MinHeight = 44, HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            _error.IsVisible = false;
            try
            {
                await execute();
            }
            catch (Exception error)
            {
                ShowError(Pick($"Не удалось перейти · {error.Message}", $"Navigation failed · {error.Message}"));
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.IsVisible = true;
    }
}
