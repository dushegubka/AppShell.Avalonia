namespace AppShell.Avalonia.SampleApp.Examples.LifeLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using System.ComponentModel;

internal sealed class LifeDemo : INotifyPropertyChanged
{
    private readonly ShellLifecycle _lifecycle;

    public LifeDemo(ShellLifecycle lifecycle)
    {
        _lifecycle = lifecycle;
    }

    internal StackPanel Body { get; } = new() { Spacing = 12 };
    internal StackPanel Metrics { get; } = new() { Spacing = 4 };
    public event PropertyChangedEventHandler? PropertyChanged;

    private string Query { get; set; } = "";
    private int SelectedId { get; set; }
    private bool AutoRefresh { get; set; } = true;

    internal static TextBlock Label(string text, double size = 14) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = Brush.Parse("#39445D"),
        TextWrapping = TextWrapping.Wrap
    };

    private void Title(string text)
    {
        var heading = Label(text, 21);
        heading.FontWeight = FontWeight.Bold;
        Body.Children.Add(heading);
    }

    private TextBlock Result(string initial)
    {
        var value = Label(initial, 16);
        value.Foreground = Brush.Parse("#4146BA");
        Body.Children.Add(new Border
        {
            Background = Brush.Parse("#F0F2FF"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Child = value
        });
        return value;
    }

    private Action Count(string name)
    {
        var label = Label(name + " · 0", 13);
        Metrics.Children.Add(label);
        var count = 0;
        return () => label.Text = $"{name} · {++count}";
    }

    internal void Configure(RecipeId id, AppShellSession session)
    {
        switch (id)
        {
            case RecipeId.Debounce:
                Search();
                break;
            case RecipeId.FirstLoad:
                Catalog();
                break;
            case RecipeId.Polling:
                MonitorMachines();
                break;
            case RecipeId.ThreeOperations:
                Terminal();
                break;
            case RecipeId.SelectionRefresh:
                Product();
                break;
            case RecipeId.RetryRequest:
                Warehouse();
                break;
            case RecipeId.ManualRefresh:
                Feed();
                break;
            case RecipeId.PauseModal:
                Quote(session);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    private void Search()
    {
        Title(Pick("Поиск рейса", "Flight search"));
        var entry = new TextBox { PlaceholderText = Pick("Город назначения", "Destination") };
        Body.Children.Add(entry);
        var prompt = Pick("Введите «ка» и сделайте паузу на 300 мс.", "Type “ka” and pause for 300 ms.");
        var result = Result(prompt);
        var count = Count(Pick("Запросы", "Requests"));
        string[] cities = Pick("Казань,Калуга,Калининград,Москва,Сочи", "Kazan,Kaluga,Kaliningrad,Moscow,Sochi")
            .Split(',');
        entry.TextChanged += (_, _) =>
        {
            Query = entry.Text?.Trim() ?? "";
            result.Text = Query.Length == 0 ? prompt : Pick("Ожидание ввода…", "Waiting for input…");
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Query)));
        };

        _lifecycle.Add(LifecycleOperation.WhileCurrent(async ct =>
        {
            var query = Query;
            if (query.Length == 0)
            {
                return;
            }

            count();
            result.Text = Pick("Поиск…", "Searching…");
            await Task.Delay(350, ct);
            var matches = cities.Where(city => city.Contains(query, StringComparison.OrdinalIgnoreCase));
            ct.ThrowIfCancellationRequested();
            var routes = string.Join("\n", matches);
            result.Text = routes.Length == 0 ? Pick("Рейсов нет", "No flights") : routes;
        }).RestartOn(this, nameof(Query)).Debounce(TimeSpan.FromMilliseconds(300)));
    }

    private void Catalog()
    {
        Title(Pick("Каталог", "Catalog"));
        var result = Result(Pick("Загрузка категорий…", "Loading categories…"));
        Body.Children.Add(Label(Pick("Откройте отчёт и вернитесь. Категории загрузятся только один раз.",
            "Open the report and return. Categories load only once.")));
        var count = Count(Pick("Загрузки каталога", "Catalog loads"));
        _lifecycle.Once(async ct =>
        {
            count();
            await Task.Delay(550, ct);
            result.Text = Pick("Освещение\nМебель\nТекстиль", "Lighting\nFurniture\nTextiles");
        });
    }

    private void MonitorMachines()
    {
        Title(Pick("Оборудование", "Equipment"));
        var result = Result(Pick("Ожидание первого опроса…", "Waiting for the first poll…"));
        Body.Children.Add(Label(Pick(
            "Опрос каждые 5 секунд. Оставьте отчёт открытым на 10 секунд и проверьте число запросов.",
            "Polling every 5 seconds. Keep the report open for 10 seconds and check the request count.")));
        var poll = Count(Pick("Запросы к датчику", "Sensor requests"));
        var start = Count(Pick("Запуски опроса", "Polling starts"));
        _lifecycle.WhileActive(async ct =>
        {
            start();
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
            while (await timer.WaitForNextTickAsync(ct))
            {
                poll();
                result.Text = Pick("Станок 04", "Machine 04") +
                              $" · {DateTime.Now:HH:mm:ss}\n{Random.Shared.Next(40, 55)} °C";
            }
        });
    }

    private void Terminal()
    {
        Title(Pick("Торговый терминал", "Trading terminal"));
        var directory = Label(Pick("Загрузка инструментов…", "Loading instruments…"));
        Body.Children.Add(directory);
        var details = Label("");
        Body.Children.Add(details);
        var price = Result("");
        var load = Count(Pick("Справочник", "Directory") + " · Once");
        var refresh = Count(Pick("Карточка", "Details") + " · WhileCurrent");
        var stream = Count(Pick("Цены", "Prices") + " · WhileActive");
        _lifecycle.Once(async ct =>
        {
            load();
            await Task.Delay(450, ct);
            directory.Text = Pick("Золото   /   Серебро   /   Платина", "Gold   /   Silver   /   Platinum");
        });
        _lifecycle.WhileCurrent(async ct =>
        {
            refresh();
            await Task.Delay(200, ct);
            details.Text = Pick("Золото за унцию", "Gold per ounce") + $" · {DateTime.Now:HH:mm:ss}";
        });
        _lifecycle.WhileActive(ct =>
        {
            stream();
            return StreamPrices(price, ct);
        });
    }

    private static async Task StreamPrices(TextBlock label, CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        do
        {
            label.Text = $"{Random.Shared.Next(2280, 2340):N0} $  ·  {DateTime.Now:HH:mm:ss}";
        } while (await timer.WaitForNextTickAsync(ct));
    }

    private void Product()
    {
        Title(Pick("Карточка товара", "Product details"));
        var items = new ComboBox
        {
            ItemsSource = new[]
                { Pick("A · Лампа", "A · Lamp"), Pick("B · Стол", "B · Desk"), Pick("C · Стул", "C · Chair") },
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        Body.Children.Add(items);
        var details = Result("");
        Body.Children.Add(Label(Pick("Ответ A занимает 2 секунды. Выберите B до завершения загрузки.",
            "A takes 2 seconds. Select B before it finishes.")));
        items.SelectionChanged += (_, _) =>
        {
            if (items.SelectedIndex < 0)
            {
                return;
            }

            SelectedId = items.SelectedIndex;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedId)));
        };
        var start = Count(Pick("Начатые запросы", "Requests started"));
        var finish = Count(Pick("Полученные ответы", "Responses received"));
        int[] stock = [12, 38, 9];
        _lifecycle.Add(LifecycleOperation.WhileCurrent(async ct =>
        {
            var id = SelectedId;
            start();
            details.Text = Pick("Загрузка…", "Loading…");
            await Task.Delay(id == 0 ? 2000 : 400, ct);
            ct.ThrowIfCancellationRequested();
            finish();
            details.Text = $"{(char)('A' + id)} · " + Pick("Остаток", "In stock") + $"  {stock[id]}";
        }).RestartOn(this, nameof(SelectedId)));
    }

    private void Warehouse()
    {
        Title(Pick("Цены на складе", "Warehouse prices"));
        var warehouse = new ComboBox
        {
            ItemsSource = new[] { Pick("Север", "North"), Pick("Юг", "South") },
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        Body.Children.Add(warehouse);
        var result = Result("");
        var count = Count(Pick("Попытки", "Attempts"));
        var first = true;
        var loaded = false;

        void UpdatePrice()
        {
            if (loaded)
            {
                result.Text = Pick("Цена лампы", "Lamp price") +
                              (warehouse.SelectedIndex == 0 ? " · 2 190 ₽" : " · 2 250 ₽");
            }
        }

        warehouse.SelectionChanged += (_, _) => UpdatePrice();
        var prices = LifecycleOperation.Once(async ct =>
        {
            count();
            result.Text = Pick("Загрузка цен…", "Loading prices…");
            await Task.Delay(500, ct);
            if (first)
            {
                first = false;
                throw new IOException(
                    Pick("Связь прервалась. Повторите запрос.", "Connection lost. Retry the request."));
            }

            loaded = true;
            UpdatePrice();
        });
        var retry = new Button
            { Content = Pick("Повторить", "Retry"), Command = prices.RetryCommand, IsVisible = false };
        retry.Classes.Add("primary");
        Body.Children.Add(retry);
        prices.PropertyChanged += (_, _) =>
        {
            retry.IsVisible = prices.HasError;
            if (prices.Error is { } error)
            {
                result.Text = error.Message;
            }
        };
        _lifecycle.Add(prices);
    }

    private void Feed()
    {
        Title(Pick("Лента сообщений", "Message feed"));
        var check = new CheckBox { Content = Pick("Автообновление", "Auto refresh"), IsChecked = AutoRefresh };
        Body.Children.Add(check);
        var latest = Result("");
        Body.Children.Add(Label(Pick("Отключите обновление и дважды смените раздел. Счётчик останется прежним.",
            "Turn off updates and switch sections twice. The count will stay the same.")));
        check.IsCheckedChanged += (_, _) =>
        {
            AutoRefresh = check.IsChecked == true;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AutoRefresh)));
        };
        var count = Count(Pick("Запросы", "Requests"));
        var message = 0;
        _lifecycle.Add(LifecycleOperation.Create(async ct =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
            do
            {
                count();
                latest.Text = Pick("Сообщение", "Message") + $" № {++message}  ·  {DateTime.Now:HH:mm:ss}";
            } while (await timer.WaitForNextTickAsync(ct));
        }).While(s => s.IsActive && AutoRefresh).ReevaluateOn(this, nameof(AutoRefresh)));
    }

    private void Quote(AppShellSession session)
    {
        Title(Pick("Золото за унцию", "Gold per ounce"));
        var price = Result("");
        var order = new Button { Content = Pick("Оформить заказ", "Place order") };
        order.Classes.Add("primary");
        Body.Children.Add(order);
        var outcome = Label(Pick("Пока открыт диалог, цена зафиксирована.",
            "The quote freezes while the dialog is open."));
        Body.Children.Add(outcome);
        order.Click += async (_, _) =>
        {
            var quote = price.Text;
            var confirmed = await session.Dialogs.ConfirmAsync(Pick("Купить по цене ", "Buy at ") + quote + "?");
            outcome.Text = confirmed ? Pick("Заказ оформлен", "Order placed") : Pick("Заказ отменён", "Order canceled");
        };
        var count = Count(Pick("Запуски потока", "Stream starts"));
        _lifecycle.Add(LifecycleOperation.Create(ct =>
        {
            count();
            return StreamPrices(price, ct);
        }).While(s => s.IsActive && !s.HasModalOverlay));
    }
}
