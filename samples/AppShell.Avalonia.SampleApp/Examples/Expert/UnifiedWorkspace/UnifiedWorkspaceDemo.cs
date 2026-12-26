namespace AppShell.Avalonia.SampleApp.Examples.Expert.UnifiedWorkspace;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Windows;
using static WorkspaceUi;

internal sealed class UnifiedWorkspaceDemo : UserControl, IAsyncDisposable
{
    private readonly AppShellSession _session = new();
    private readonly NavigationRegion _dispatch = new();
    private readonly NavigationRegion _schedule = new();

    private readonly Shipment[] _shipments =
    [
        new(427, Pick("Галерея", "Gallery"), Pick("Западный причал", "West Pier"),
            Pick("Панели для выставки", "Exhibition panels"), 4, 120),
        new(428, Pick("Студия", "Studio"), Pick("Северный склад", "North warehouse"),
            Pick("Комплект освещения", "Lighting kit"), 6, 84),
        new(429, Pick("Мастерская", "Workshop"), Pick("Парк, ворота 3", "Park, gate 3"),
            Pick("Монтажный инструмент", "Assembly tools"), 2, 38)
    ];

    private readonly List<string> _history = [];
    private readonly TextBlock _title = Label("", 23, true);
    private readonly TextBlock _cargo = Label("", 18, true);
    private readonly TextBlock _address = Label("", 17, true);
    private readonly TextBlock _quantity = Label("", 13);
    private readonly TextBlock _status = Label("", 15, true);
    private readonly TextBlock _progress = Label("", 13, true);
    private readonly TextBlock _message = Label("");
    private readonly TextBlock _menu = Label("", 12);
    private readonly StackPanel _board = new() { Spacing = 10 };
    private readonly StackPanel _completed = new() { Spacing = 10, Margin = new Thickness(16) };
    private readonly AppShell _shell;
    private readonly ShellWindows<Shipment> _windows;
    private Shipment _current;
    private ReviewWindow? _review;
    private Task? _reviewTask;
    private bool _disposed;
    private Task? _shutdown;

    public UnifiedWorkspaceDemo()
    {
        _current = _shipments[0];
        _windows = new ShellWindows<Shipment>((item, session) => _review = new ReviewWindow(item, session));
        _shell = new AppShell
        {
            Session = _session, HandleSystemBack = false, IsAdaptive = true, PageTransition = null,
            Background = Brushes.White, ClipToBounds = true
        };
        _shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar, Placement = Dock.Bottom });
        _shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 540, Menu = NavigationMenu.Rail, Placement = Dock.Left, Width = 70,
            Labels = NavigationLabels.Never
        });
        _shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 780, Menu = NavigationMenu.Sidebar, Placement = Dock.Left, Width = 164
        });
        _shell.SizeChanged += (_, e) => _menu.Text = $"{_shell.NavigationMenu}   •   {e.NewSize.Width:0} DIP";
        _shell.Header = Toolbar();
        Section(_shell, "dispatch", Pick("Отправка", "Dispatch"), RegionHost(_dispatch, Dashboard),
            "M2 5 L12 1 22 5 12 10 Z M2 5 V17 L12 23 22 17 V5 M12 10 V23");
        Section(_shell, "schedule", Pick("Рейсы", "Schedule"), RegionHost(_schedule, () => Scroll(_board)),
            "M2 4 H22 V22 H2 Z M2 10 H22 M7 1 V7 M17 1 V7 M6 15 H12");
        Section(_shell, "approved", Pick("Готово", "Approved"), new ScrollViewer { Content = _completed },
            "M2 11 L9 18 22 4");
        _shell.SelectedIndex = 0;
        Update(Pick("Выберите отправку, задайте маршрут и передайте его в окно B.",
            "Choose a dispatch, set its route and send it to window B."));
        Content = new Border
        {
            Child = Surface(_shell), ClipToBounds = true, Background = Brushes.White,
            BorderThickness = new Thickness(1), BorderBrush = Brush.Parse("#D9DEEB"),
            CornerRadius = new CornerRadius(12)
        };
        DetachedFromVisualTree += async (_, _) => await DisposeAsync();
    }

    private static Grid RegionHost(NavigationRegion region, Func<Control> root)
    {
        var host = new NavigationPage();
        NavigationPage.SetHasNavigationBar(host, false);
        AppShell.SetRegion(host, region);
        var initialized = false;
        host.Loaded += async (_, _) =>
        {
            if (initialized) return;
            initialized = true;
            await region.ReplaceStackAsync(new ShellPageRequest(Page(root())));
        };
        return new Grid { Children = { host } };
    }

    private Control Dashboard()
    {
        var review = ActionButton(Pick("Согласовать в окне B", "Review in window B"), BeginReview, true);
        var heading = new DockPanel();
        DockPanel.SetDock(_progress, Dock.Right);
        _progress.VerticalAlignment = VerticalAlignment.Center;
        heading.Children.Add(_progress);
        heading.Children.Add(_title);
        return Scroll(Stack(
            Label(Pick("ОКНО A    /    ДИСПЕТЧЕРСКАЯ", "WINDOW A    /    DISPATCH DESK"), 12, true),
            heading,
            Card(
                Stack(_cargo, _quantity, new Border { Height = 1, Background = Brush.Parse("#D7D1FA") },
                    Label(Pick("Пункт назначения", "Destination"), 13), _address),
                "#EFEEFF"),
            _status, _message, review,
            ActionButton(Pick("Состав отправки", "Packing list"), OpenContents), _menu));
    }

    private Control Toolbar()
    {
        var tools = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), ColumnSpacing = 4,
            Background = Brush.Parse("#F5F6FC"), Margin = new Thickness(5)
        };
        Edge(0, Pick("Очередь", "Queue"), DrawerPlacement.Left, 266, Queue);
        Edge(1, Pick("Маршрут", "Route"), DrawerPlacement.Top, 268, Route);
        Edge(2, Pick("Карточка", "Details"), DrawerPlacement.Right, 267, Details);
        Edge(3, Pick("Журнал", "Activity"), DrawerPlacement.Bottom, 245, Activity);
        return tools;

        void Edge(int index, string caption, DrawerPlacement placement, double length,
            Func<DrawerPage, Control> body)
        {
            var pane = new DrawerPage
            {
                DrawerPlacement = placement, DrawerLength = length, DrawerBreakpointLength = 0,
                DrawerLayoutBehavior = DrawerLayoutBehavior.Overlay, DrawerBehavior = DrawerBehavior.Flyout,
                DrawerBackground = Brushes.White, BackdropBrush = Brush.Parse("#54303962")
            };
            Drawer.SetTransition(pane, new DrawerSlide());
            _shell.Drawers.Add(pane);
            var button = ActionButton(caption, () =>
            {
                pane.Drawer = Scroll(body(pane));
                pane.IsOpen = true;
            });
            button.Padding = new Thickness(3, 8);
            button.FontSize = 13;
            Grid.SetColumn(button, index);
            tools.Children.Add(button);
        }
    }

    private static Button CloseDrawer(DrawerPage pane) =>
        ActionButton(Pick("Закрыть", "Close"), () => pane.IsOpen = false);

    private Control Queue(DrawerPage drawer)
    {
        var rows = Stack(Label(Pick("Выберите отправку", "Choose a dispatch"), 18, true));
        foreach (var order in _shipments)
        {
            rows.Children.Add(ActionButton($"#{order.Number}  ·  {order.Customer}", async () =>
            {
                drawer.IsOpen = false;
                await SelectAsync(order);
            }, order == _current));
            rows.Children.Add(Label(order.Destination));
        }

        rows.Children.Add(CloseDrawer(drawer));
        return rows;
    }

    private async Task SelectAsync(Shipment item)
    {
        if (_dispatch.CanGoBack)
            await _dispatch.GoBackAsync();
        _current = item;
        Update(Pick($"Выбрана отправка #{item.Number}", $"Selected dispatch #{item.Number}"));
        await _session.Navigation.SelectSectionAsync(new ShellSectionId("dispatch"));
    }

    private Control Route(DrawerPage drawer)
    {
        var order = _current;
        var address = new TextBox { Text = order.Destination, MaxLength = 90 };
        var error = Label("");
        error.IsVisible = false;
        var apply = ActionButton(Pick("Применить", "Apply"), () =>
        {
            if (string.IsNullOrWhiteSpace(address.Text))
            {
                error.Text = Pick("Укажите пункт назначения", "Enter a destination");
                error.IsVisible = true;
                address.Focus();
                return;
            }

            var value = address.Text.Trim();
            if (value != order.Destination)
            {
                order.Destination = value;
                order.ApprovedBy = null;
                Update(Pick("Адрес изменён", "Route changed") + $" • {value}");
            }

            drawer.IsOpen = false;
        }, true);
        return Stack(Label(Pick($"Маршрут #{order.Number}", $"Route #{order.Number}"), 18, true),
            Label(Pick("Пункт назначения", "Destination")), address, error, apply, CloseDrawer(drawer));
    }

    private Control Details(DrawerPage drawer) => Stack(
        Label(Pick("Накладная", "Packing slip"), 19, true), Label($"#{_current.Number}  ·  {_current.Customer}"),
        Label(_current.Cargo), Label(_current.Summary), Label(_current.Destination, 16, true), Label(_current.Status),
        ActionButton(Pick("Показать состав", "View contents"), async () =>
        {
            drawer.IsOpen = false;
            await _session.Navigation.SelectSectionAsync(new ShellSectionId("dispatch"));
            OpenContents();
        }, true), CloseDrawer(drawer));

    private Control Activity(DrawerPage drawer)
    {
        var rows = Stack(Label(Pick("Журнал отправок", "Dispatch activity"), 19, true), CloseDrawer(drawer));
        foreach (var entry in _history)
            rows.Children.Add(Label(entry));
        return rows;
    }

    private async void OpenContents()
    {
        if (_dispatch.CanGoBack)
            return;
        var order = _current;
        var page = Stack(Label(Pick($"Состав отправки #{order.Number}", $"Packing list #{order.Number}"), 21, true),
            Card(Stack(Label(order.Cargo, 17, true), Label(order.Summary))),
            Label(Pick("Упаковка: ударопрочные контейнеры с пломбой.",
                "Packaging: sealed, impact-resistant containers.")),
            ActionButton(Pick("К отправке", "Back to dispatch"), async () => await _dispatch.GoBackAsync(), true));
        await _dispatch.PushAsync(new ShellPageRequest(Page(Scroll(page))));
    }

    private void Update(string message, Shipment? subject = null)
    {
        _title.Text = Pick($"Отправка #{_current.Number}", $"Dispatch #{_current.Number}");
        _cargo.Text = $"{_current.Customer}   •   {_current.Cargo}";
        _address.Text = _current.Destination;
        _quantity.Text = _current.Summary;
        _status.Text = _current.Status;
        _status.Foreground = Brush.Parse(_current.ApprovedBy is null ? "#6A4B14" : "#057047");
        var approved = _shipments.Count(order => order.ApprovedBy is not null);
        _progress.Text = Pick($"Готово: {approved}/{_shipments.Length}", $"Approved: {approved}/{_shipments.Length}");
        var entry = $"#{(subject ?? _current).Number}   ·   {message}";
        _message.Text = subject is not null && subject != _current ? entry : message;
        _history.Insert(0, entry);
        if (_history.Count > 30)
            _history.RemoveAt(30);
        RefreshBoard();
    }

    private void RefreshBoard()
    {
        _board.Children.Clear();
        _completed.Children.Clear();
        _board.Children.Add(Label(Pick("Рейсы на сегодня", "Today's schedule"), 22, true));
        _completed.Children.Add(Label(Pick("Подтверждённые отправки", "Approved dispatches"), 22, true));
        foreach (var shipment in _shipments)
        {
            var title = $"#{shipment.Number}   •   {shipment.Customer}";
            _board.Children.Add(Card(Stack(Label(title, 17, true), Label(shipment.Destination),
                ActionButton(Pick("План погрузки", "Loading plan"), () => ShowPlan(shipment)))));
            if (shipment.ApprovedBy is not null)
                _completed.Children.Add(Card(Stack(Label(title, 17, true), Label(shipment.Status),
                        Label(shipment.Destination),
                        ActionButton(Pick("Открыть в диспетчерской", "Open at desk"),
                            async () => await SelectAsync(shipment))),
                    "#E4F6EE"));
        }

        if (_completed.Children.Count == 1)
        {
            _completed.Children.Add(Label(Pick(
                "В очереди три отправки. Отправьте маршрут в окно B, чтобы первая появилась здесь.",
                "Three dispatches are waiting. Review a route in window B to add the first one here.")));
            _completed.Children.Add(ActionButton(Pick("К заявке", "Open dispatch"),
                async () => await SelectAsync(_current), true));
        }
    }

    private async void ShowPlan(Shipment order)
    {
        var body = Stack(Label(Pick($"Погрузка #{order.Number}", $"Loading #{order.Number}"), 21, true),
            Card(Stack(Label(order.Customer, 18, true), Label(order.Cargo), Label(order.Summary))),
            Label(Pick($"Бригада из двух человек • {order.Crates * 5} минут",
                $"Crew of two • {order.Crates * 5} minutes")),
            ActionButton(Pick("Открыть в диспетчерской", "Open at desk"), async () => await SelectAsync(order), true),
            ActionButton(Pick("К рейсам", "Back to schedule"), async () => await _schedule.GoBackAsync()));
        await _schedule.PushAsync(new ShellPageRequest(Page(Scroll(body))));
    }

    private void BeginReview()
    {
        if (_review is { } existing)
        {
            existing.Activate();
            return;
        }

        _reviewTask = ReviewAsync(_current);
    }

    private async Task ReviewAsync(Shipment order)
    {
        try
        {
            _windows.Open(order, out var closed);
            _message.Text = Pick("Проверка идёт в окне B. Нажмите ещё раз, чтобы вернуться к нему.",
                "Review is open in window B. Click again to focus it.");
            await closed;
            if (_disposed || _review is not { } result)
                return;
            if (result.Reviewer is null)
                Update(Pick("Проверка отменена", "Review cancelled"), order);
            else if (order.Destination != result.Destination)
                Update(Pick("Адрес изменился. Отправьте маршрут на проверку заново.",
                    "Destination changed. Send the route for another review."), order);
            else
            {
                order.ApprovedBy = result.Reviewer;
                Update(order.Status, order);
            }
        }
        catch (Exception exception)
        {
            if (!_disposed)
                Update(Pick($"Окно B недоступно: {exception.Message}", $"Window B unavailable: {exception.Message}"));
        }
        finally
        {
            _review = null;
        }
    }

    public ValueTask DisposeAsync() => new(_shutdown ??= CloseAsync());

    private async Task CloseAsync()
    {
        _disposed = true;
        _review?.Close();
        if (_reviewTask is not null)
            await _reviewTask;
        await _session.DisposeAsync();
    }
}
