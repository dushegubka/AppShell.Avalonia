namespace AppShell.Avalonia.SampleApp.Examples.ToastLabs;

using System.Collections.Specialized;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class ToastLab : IAsyncDisposable
{
    private static readonly TimeSpan LongDisplay = TimeSpan.FromSeconds(30);
    private readonly AppShellSession _session = new() { DefaultToastDuration = TimeSpan.FromSeconds(3) };

    private readonly AppShellOverlayHost _host = new()
    {
        MaxVisibleToasts = 2,
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch,
        ClipToBounds = true,
        MinHeight = 132
    };

    private readonly WrapPanel _actions = new();
    private readonly TextBlock _status = Label("");
    private readonly CancellationTokenSource _lifetime = new();

    private IToastService Toasts => _session.Toasts;

    internal ToastLab(RecipeId id)
    {
        _host.Session = _session;
        _host.Resources["AppShell.Overlay.Padding"] = new Thickness(12, 4);
        _host.Resources["AppShell.Overlay.ToastMargin"] = new Thickness(8);
        var hint = id switch
        {
            RecipeId.Scope => Owners(false),
            RecipeId.ToastOwners => Owners(true),
            RecipeId.Progress => Progress(),
            RecipeId.JobKeys => Jobs(),
            RecipeId.Policy => Policy(),
            RecipeId.Position => Position(),
            RecipeId.ToastPoint => Measurement(),
            RecipeId.ToastHover => Hover(),
            RecipeId.ToastOverload => Overload(),
            RecipeId.UndoDelete => Trash(),
            RecipeId.ToastInput => Reply(),
            RecipeId.ToastDuration => Duration(),
            RecipeId.PolicyDuration => PolicyDuration(),
            RecipeId.ToastPriority => Priority(),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        AutomationProperties.SetHelpText(_actions, hint);
        var body = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        var surface = new Grid
        {
            Background = Brush.Parse("#F5F6FF"),
            RowDefinitions = new RowDefinitions("Auto,*")
        };
        var header = new StackPanel
            { Margin = new Thickness(12, 6, 12, 0), Spacing = 2 };
        var counter = Label("");
        counter.FontWeight = FontWeight.SemiBold;
        header.Children.Add(counter);
        header.Children.Add(_status);
        Grid.SetRow(_host, 1);
        surface.Children.Add(header);
        surface.Children.Add(_host);
        ((INotifyCollectionChanged)_host.Toasts).CollectionChanged += (_, _) => RefreshCount();

        void RefreshCount()
        {
            var count = _host.Toasts.Count;
            counter.Text = Pick($"Уведомления на экране • {count} из {_host.MaxVisibleToasts}",
                $"Visible notifications • {count} of {_host.MaxVisibleToasts}");
        }

        RefreshCount();
        var preview = new Border
        {
            ClipToBounds = true,
            CornerRadius = new CornerRadius(12),
            BorderBrush = Brush.Parse("#DFE3F8"),
            BorderThickness = new Thickness(1),
            Child = surface
        };
        Grid.SetRow(preview, 1);
        body.Children.Add(_actions);
        body.Children.Add(preview);
        _status.Foreground = Brush.Parse("#4845B4");
        View = new ScrollViewer { Content = body };
    }

    internal Control View { get; }

    public async ValueTask DisposeAsync()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        await _session.DisposeAsync();
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text, FontSize = 14, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#39415C")
    };

    private static Button ButtonFor(string caption, bool primary = false)
    {
        var button = new Button { Content = caption };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        return button;
    }

    private Button ActionButton(string caption, Func<Task> run)
    {
        var button = ButtonFor(caption, _actions.Children.Count == 0);
        button.Padding = new Thickness(8, 4);
        button.Margin = new Thickness(0, 0, 6, 6);
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try
            {
                await run();
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        _actions.Children.Add(button);
        return button;
    }

    private string Owners(bool compare)
    {
        var title = Pick("Документы", "Documents");
        var root = new ContentPage
            { Header = title, Content = Label(Pick("Документы • Черновик", "Documents • Draft")) };
        var shell = new Shell
        {
            Session = _session, HandleSystemBack = false, IsAdaptive = false, PageTransition = null,
            NavigationMenu = global::AppShell.Avalonia.Controls.NavigationMenu.Bar
        };
        var section = new ShellSection { Id = "docs", Header = title, Content = root, PageTransition = null };
        Shell.SetIsNavigationVisible(section, false);
        Shell.SetIsNavigationVisible(root, false);
        NavigationPage.SetHasNavigationBar(root, false);
        NavigationPage.SetHasNavigationBar(section, false);
        shell.Items.Add(section);
        shell.SelectedIndex = 0;
        _host.Content = shell;
        _status.Text = Pick("Черновик закрыт", "Draft closed");
        var nav = _session.Navigation;
        Task<OverlayDismissal>? reminder = null;
        var toggle = ActionButton(Pick("Открыть черновик", "Open draft"), ToggleDocument);

        async Task ToggleDocument()
        {
            if (nav.CanGoBack)
            {
                if (await nav.GoBackAsync() == NavigationResult.Completed && reminder is not null)
                {
                    var reason = await reminder;
                    _status.Text = reason == OverlayDismissal.OwnerClosed
                        ? Pick("Подсказка закрылась вместе со страницей (OwnerClosed).",
                            "The hint closed with the page (OwnerClosed).")
                        : Pick($"Подсказка закрылась раньше • {reason}", $"Hint closed earlier • {reason}");
                    reminder = null;
                }

                return;
            }

            var draft = new ContentPage
                { Header = Pick("Черновик", "Draft"), Content = Label(Pick("Редактор черновика", "Draft editor")) };
            NavigationPage.SetHasNavigationBar(draft, false);
            if (await nav.PushAsync(new ShellPageRequest(draft)) != NavigationResult.Completed ||
                await nav.GetCurrentPageScopeAsync() is not { } page)
            {
                _status.Text = Pick("Не удалось открыть документ.", "Could not open the document.");
                return;
            }

            reminder = page.Toasts.ShowAsync(
                compare
                    ? Pick("Выберите строку", "Select a line")
                    : Pick("Есть несохранённые правки", "Unsaved changes"), LongDisplay);
            if (compare)
            {
                Toasts.Notify(Pick("Резервная копия готова", "Backup complete"), LongDisplay);
            }

            _status.Text = Pick("Черновик открыт. Закройте его до истечения 30 секунд.",
                "Draft open. Close it within 30 seconds.");
        }

        nav.Changed += (_, snapshot) =>
            toggle.Content = snapshot.CanGoBack
                ? Pick("Закрыть документ", "Close document")
                : Pick("Открыть черновик", "Open draft");
        return compare
            ? Pick(
                "Откройте черновик, затем нажмите «Закрыть документ». Исчезнет только подсказка страницы. Сообщение о копии останется.",
                "Open the draft, then select Close document. Only the page hint disappears. The backup message stays visible.")
            : Pick(
                "Откройте черновик и закройте документ, пока видно напоминание. Проверьте причину закрытия уведомления.",
                "Open the draft and close the document while the reminder is visible. Check why the toast closed.");
    }

    private string Progress()
    {
        _status.Text = Pick("Отчёт.csv • 0 %", "Report.csv • 0%");
        ActionButton(Pick("Запустить экспорт", "Start export"), async () =>
        {
            var token = _lifetime.Token;
            var key = new ToastKey("report");
            _status.Text = Pick("Отчёт.csv • 0 %", "Report.csv • 0%");
            var closed = Toasts.ShowAsync(key, Pick("Готовим отчёт", "Preparing report"), LongDisplay);
            for (var percent = 10; percent <= 100; percent += 10)
            {
                if (await Task.WhenAny(Task.Delay(400, token), closed) == closed || token.IsCancellationRequested)
                {
                    _status.Text = Pick("Уведомление закрыто.", "Toast closed.");
                    return;
                }

                _status.Text = Pick($"Отчёт.csv • {percent} %", $"Report.csv • {percent}%");
                var updated = percent == 100
                    ? await Toasts.UpdateAsync(key, Pick("Экспорт завершён", "Export complete"),
                        TimeSpan.FromSeconds(3))
                    : await Toasts.UpdateAsync(key, Pick($"Экспорт • {percent} %", $"Export • {percent}%"),
                        progress: percent / 100d);
                if (!updated)
                {
                    _status.Text = Pick("Экспорт больше не отображается.", "The export toast is no longer visible.");
                    return;
                }
            }

            await closed;
        });
        return Pick(
            "Нажмите «Запустить экспорт». В течение 4 секунд следите за шкалой в одном уведомлении. Затем появится итог.",
            "Select Start export and watch the same toast update for 4 seconds. It then displays the result.");
    }

    private string Jobs()
    {
        _status.Text = Pick("Продажи и остатки готовы к экспорту.", "Sales and stock are ready for export.");
        var sales = new ToastKey("sales");
        var stock = new ToastKey("stock");
        ActionButton(Pick("Запустить оба", "Start both"), async () =>
        {
            _status.Text = Pick("Два экспорта с разными ключами.", "Two exports with separate keys.");
            var first = Toasts.ShowAsync(sales, Pick("Продажи", "Sales"), LongDisplay);
            var second = Toasts.ShowAsync(stock, Pick("Остатки", "Stock"), LongDisplay);
            await Task.WhenAll(first, second);
        });
        ActionButton(Pick("Продажи 40 %", "Sales 40%"), () => UpdateJob(sales, Pick("Продажи", "Sales"), 0.4));
        ActionButton(Pick("Остатки 70 %", "Stock 70%"), () => UpdateJob(stock, Pick("Остатки", "Stock"), 0.7));
        return Pick(
            "Нажмите «Запустить оба», затем «Продажи 40 %» и «Остатки 70 %». Закройте один тост и попробуйте обновить его снова.",
            "Select Start both, then Sales 40% and Stock 70%. Dismiss one toast and try updating it again.");
    }

    private async Task UpdateJob(ToastKey key, string name, double progress)
    {
        var message = $"{name} • {progress * 100:0} %";
        _status.Text = await Toasts.UpdateAsync(key, message, progress: progress)
            ? message
            : Pick($"{name} • нет активного уведомления", $"{name} • no active toast");
    }

    private string Policy()
    {
        _status.Text = Pick("Подписки • проверка включена, новости отключены.",
            "Subscriptions • review on, news muted.");
        var muted = new ToastKey("muted");
        var review = new ToastKey("review");
        _host.ToastStackPolicy = ToastStackPolicies.Custom(
            (snapshot, token) =>
            {
                token.ThrowIfCancellationRequested();
                return new ToastStackPlan(
                    snapshot.Items.Where(item => item.Key == review).Select(item => item.Id).ToArray(),
                    snapshot.Items.Where(item => item.Key == muted).Select(item => item.Id).ToArray());
            },
            appliesTo: item => item.Key == muted || item.Key == review,
            execution: OperatingSystem.IsBrowser() ? ToastStackExecution.Inline : ToastStackExecution.Background,
            defaultDuration: TimeSpan.FromSeconds(12));

        ActionButton(Pick("Проверить каналы", "Check channels"), async () =>
        {
            _status.Text = Pick("Проверяем подписки…", "Checking subscriptions…");
            var hidden = Toasts.ShowAsync(muted, Pick("Новости канала", "Channel news"));
            var visible = Toasts.ShowAsync(review, Pick("Запрос проверки • 12 с", "Review requested • 12 s"));
            Toasts.Notify(Pick("Сохранено • 3 с", "Saved • 3 s"));
            var reason = await hidden;
            _status.Text = reason == OverlayDismissal.DismissedByPolicy
                ? Pick("Канал muted отклонён (DismissedByPolicy).",
                    "The muted channel was filtered out (DismissedByPolicy).")
                : Pick($"Результат фильтра • {reason}", $"Filter result • {reason}");
            await visible;
        });
        return Pick(
            "Нажмите «Проверить каналы». Увидите сохранение и запрос проверки. Строка результата объяснит, что случилось с новостями.",
            "Select Check channels. Look for the save confirmation and review request. The result explains what happened to the news.");
    }

    private string Position()
    {
        _host.MinHeight = 280;
        _status.Text = Pick("Очередь (24, 72) • подсказка (24, 180)", "Stack (24, 72) • hint (24, 180)");
        _host.ToastStackPosition = new Point(24, 72);
        _host.ToastCorner = ToastCorner.TopRight;
        ActionButton(Pick("Показать оба", "Show both"), async () =>
        {
            Toasts.Notify(Pick("В очереди", "Queued"));
            _status.Text = _host.ToastStackPosition is null
                ? Pick("Стек справа вверху • подсказка (24, 180)", "Stack at top right • hint (24, 180)")
                : Pick("Стек (24, 72) • подсказка (24, 180)", "Stack (24, 72) • hint (24, 180)");
            await Toasts.ShowAtAsync(new Point(24, 180), Pick("Синхронизировано", "Synced"));
        });
        ActionButton(Pick("Сменить позицию", "Move stack"), () =>
        {
            _host.ToastStackPosition = _host.ToastStackPosition is null ? new Point(24, 72) : null;
            _status.Text = _host.ToastStackPosition is null
                ? Pick("Стек справа вверху", "Stack at top right")
                : Pick("Стек (24, 72)", "Stack (24, 72)");
            return Task.CompletedTask;
        });
        return Pick("Нажмите «Показать оба», затем «Сменить позицию». Сдвинется только сообщение «В очереди».",
            "Select Show both, then Move stack. Only the Queued message moves.");
    }

    private string Measurement()
    {
        _status.Text = Pick("Чертёж • отрезок для измерения", "Drawing • line to measure");
        _host.MinHeight = 168;
        var ruler = new Border
        {
            Width = 120, Height = 10, Background = Brush.Parse("#5750CD"),
            Margin = new Thickness(24, 8, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
        };

        _host.Content = ruler;
        ActionButton(Pick("Измерить", "Measure"), async () =>
        {
            if (ruler.TranslatePoint(new Point(ruler.Bounds.Width, ruler.Bounds.Height + 12), _host) is { } point)
            {
                _status.Text = Pick($"Конец отрезка • X {point.X:0}, Y {point.Y:0}",
                    $"Line endpoint • X {point.X:0}, Y {point.Y:0}");
                await Toasts.ShowAtAsync(point, "120 DIP", TimeSpan.FromSeconds(5));
            }
        });
        ActionButton(Pick("Сохранить", "Save"), () => Toasts.ShowAsync(Pick("Сохранено", "Saved")));
        return Pick("Нажмите «Измерить», затем «Сохранить». Размер появится у конца линии, а подтверждение — в углу.",
            "Select Measure, then Save. The length appears at the end of the line and the confirmation appears in the corner.");
    }

    private string Hover()
    {
        _host.PauseToastsOnHover = true;
        var file = Pick("Отчёты / Ноябрь / Продажи.csv", "Reports / November / Sales.csv");
        _status.Text = Pick($"Файл • {file}", $"File • {file}");
        ActionButton(Pick("С паузой", "With pause"), () => ShowFile(true));
        ActionButton(Pick("Без паузы", "Without pause"), () => ShowFile(false));

        async Task ShowFile(bool pause)
        {
            if (_host.Toasts.Count > 0)
            {
                _status.Text = Pick("Дождитесь закрытия первого сообщения.", "Wait for the first message to close.");
                return;
            }

            _host.PauseToastsOnHover = pause;
            var start = TimeProvider.System.GetTimestamp();
            _status.Text = pause
                ? Pick("Пауза при наведении включена.", "Hover pause enabled.")
                : Pick("Таймер идёт непрерывно.", "The timer runs continuously.");
            await Toasts.ShowAsync(file, TimeSpan.FromSeconds(4));
            var elapsed = TimeProvider.System.GetElapsedTime(start);
            _status.Text = Pick($"Показ • {elapsed.TotalSeconds:F1} с. Файл • {file}",
                $"Visible for {elapsed.TotalSeconds:F1} s • {file}");
        }

        return Pick(
            "Нажмите «С паузой» и держите указатель над уведомлением 5 секунд. Уберите его и повторите без паузы.",
            "Select With pause and hover over the toast for 5 seconds. Move away, then repeat without a pause.");
    }

    private string Overload()
    {
        _host.MaxVisibleToasts = 1;
        _host.MaxPendingToasts = 0;
        var errors = new List<string>();
        var unread = 0;
        _status.Text = Pick("Очередь отключена. Единственное место свободно.",
            "Queue disabled. The only slot is free.");
        var history = Label(Pick("Журнал ошибок пуст", "Error log is empty"));
        history.Margin = new Thickness(16, 0, 16, 12);
        _host.Content = history;
        ActionButton(Pick("Занять место", "Fill slot"),
            () => Toasts.ShowAsync(Pick("Синхронизация…", "Syncing…"), TimeSpan.FromSeconds(10)));
        ActionButton(Pick("Сообщить об ошибке", "Report error"), async () =>
        {
            var message = Pick($"Сбой загрузки файла № {errors.Count + 1}",
                $"File #{errors.Count + 1} failed to upload");
            errors.Add(message);
            history.Text = string.Join(Environment.NewLine, errors.TakeLast(4));
            if (await Toasts.ShowAsync(message, TimeSpan.FromSeconds(6)) == OverlayDismissal.QueueFull)
            {
                unread++;
            }

            _status.Text = Pick($"В журнале • {errors.Count}    Пропущено (QueueFull) • {unread}",
                $"Logged • {errors.Count}    Missed (QueueFull) • {unread}");
        });
        return Pick(
            "Нажмите «Занять место», затем «Сообщить об ошибке». Проверьте, как журнал сохраняет ошибку при полной очереди.",
            "Select Fill slot, then Report error. Check that the log keeps the error when the queue is full.");
    }

    private string Trash()
    {
        _host.MinHeight = 304;
        var trash = new HashSet<string>();
        foreach (var name in new[] { Pick("Смета", "Budget"), Pick("План", "Plan") })
        {
            ActionButton(Pick($"Удалить «{name}»", $"Delete “{name}”"), async () =>
            {
                if (!trash.Add(name))
                {
                    _status.Text = Pick($"«{name}» уже в корзине", $"“{name}” is already in the trash");
                    return;
                }

                Refresh();
                var result = await Toasts.ShowAsync<string, bool>(name, context =>
                {
                    var undo = ButtonFor(Pick("Вернуть", "Restore"), true);
                    undo.Click += (_, _) => context.Complete(true);
                    return new StackPanel
                    {
                        Spacing = 6,
                        Children =
                        {
                            Label(Pick($"«{context.Input}» в корзине", $"“{context.Input}” moved to trash")), undo
                        }
                    };
                }, TimeSpan.FromSeconds(8));

                if (result is OverlayResult<bool>.Completed { Value: true })
                {
                    trash.Remove(name);
                }

                Refresh();
            });
        }

        void Refresh() => _status.Text = trash.Count == 0
            ? Pick("Корзина пуста", "Trash is empty")
            : $"{Pick("В корзине", "In trash")} • {string.Join(", ", trash)}";

        Refresh();
        return Pick(
            "Удалите оба документа. В течение 8 секунд нажмите «Вернуть» в уведомлении «План» и проверьте корзину.",
            "Delete both documents. Within 8 seconds, select Restore in the Plan toast and check the trash.");
    }

    private string Reply()
    {
        _host.MinHeight = 290;
        var anna = Pick("Анна", "Anna");
        var denis = Pick("Денис", "Denis");
        var chat = anna;
        _status.Text = Pick($"Открыт чат • {chat}", $"Active chat • {chat}");
        ActionButton(Pick("Ответить", "Reply"), async () =>
        {
            var recipient = chat;
            var result = await Toasts.ShowAsync<string, string>(recipient, context =>
            {
                var input = new TextBox { PlaceholderText = Pick("Ваш ответ", "Your reply"), MaxLength = 180 };
                var submit = ButtonFor(Pick("Отправить", "Send"), true);
                submit.IsEnabled = false;
                input.TextChanged += (_, _) => submit.IsEnabled = !string.IsNullOrWhiteSpace(input.Text);
                submit.Click += (_, _) =>
                {
                    if (!string.IsNullOrWhiteSpace(input.Text))
                    {
                        context.Complete(input.Text.Trim());
                    }
                };
                return new StackPanel
                {
                    Width = 176,
                    Spacing = 8,
                    Children =
                    {
                        Label(Pick($"Получатель • {context.Input}", $"Recipient • {context.Input}")), input, submit
                    }
                };
            });
            _status.Text = result is OverlayResult<string>.Completed sent
                ? Pick($"Отправлено в чат «{recipient}» • {sent.Value}", $"Sent to {recipient} • {sent.Value}")
                : Pick("Отправка отменена.", "Reply cancelled.");
        });
        ActionButton(Pick("Сменить чат", "Switch chat"), () =>
        {
            chat = chat == anna ? denis : anna;
            _status.Text = Pick($"Открыт чат • {chat}", $"Active chat • {chat}");
            return Task.CompletedTask;
        });
        return Pick(
            "Нажмите «Ответить», смените чат, введите текст и отправьте. Сравните имя получателя с открытым чатом.",
            "Select Reply, switch chats, enter a message and send it. Compare the recipient with the active chat.");
    }

    private string Duration()
    {
        _status.Text = Pick("Сохранение • 3 с     Конфликт • 12 с", "Save • 3 s     Conflict • 12 s");
        ActionButton(Pick("Сохранить", "Save"), () => Toasts.ShowAsync(Pick("Сохранено • 3 с", "Saved • 3 s")));
        ActionButton(Pick("Показать конфликт", "Show conflict"),
            () => Toasts.ShowAsync(Pick("Конфликт версий • 12 с", "Version conflict • 12 s"),
                TimeSpan.FromSeconds(12)));
        return Pick(
            "Нажмите «Показать конфликт» и сразу «Сохранить». Через 3 секунды останется только конфликт с таймером 12 секунд.",
            "Select Show conflict and immediately select Save. After 3 seconds, only the 12-second conflict remains.");
    }

    private string PolicyDuration()
    {
        _status.Text = Pick("Окно • 3 с     Проверка • 12 с", "Window • 3 s     Review • 12 s");
        var review = new ToastKey("review");
        _host.ToastStackPolicy = ToastStackPolicies.Custom(
            (snapshot, _) => new ToastStackPlan(snapshot.Items.Select(item => item.Id).ToArray(), []),
            appliesTo: item => item.Key == review,
            defaultDuration: TimeSpan.FromSeconds(12));
        ActionButton(Pick("Сравнить сроки", "Compare timers"), async () =>
        {
            var audit = Toasts.ShowAsync(review, Pick("Проверка • 12 с", "Review • 12 s"));
            var save = Toasts.ShowAsync(Pick("Сохранено • 3 с", "Saved • 3 s"));
            _status.Text = Pick("Действуют таймеры окна и канала.", "Both window and channel timers are running.");
            await save;
            _status.Text = Pick("Сообщение окна закрыто.", "Window message closed.");
            if (await audit != OverlayDismissal.Replaced)
            {
                _status.Text = Pick("Проверка закрыта.", "Review closed.");
            }
        });
        ActionButton(Pick("Явно 5 с", "Override to 5 s"),
            async () =>
            {
                _status.Text = Pick("Для проверки задано 5 секунд.", "Review now uses 5 seconds.");
                await Toasts.ShowAsync(review, Pick("Проверка • 5 с", "Review • 5 s"), TimeSpan.FromSeconds(5));
                _status.Text = Pick("Проверка закрыта.", "Review closed.");
            });
        return Pick(
            "Нажмите «Сравнить сроки». Через 3 секунды нажмите «Явно 5 с». Новый таймер заменит 12 секунд канала проверки.",
            "Select Compare timers. After 3 seconds select Override to 5 s. The new timer replaces the 12-second review timer.");
    }

    private string Priority()
    {
        _status.Text = Pick("Очередь пуста. Форма имеет приоритет.", "Queue empty. The form takes priority.");
        _host.MaxVisibleToasts = 1;
        _host.ToastStackPolicy = ToastStackPolicies.OrderBy(
            items => items.OrderByDescending(item => item.IsInteractive).ThenByDescending(item => item.ArrivalOrder),
            (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);

        ActionButton(Pick("Запустить очередь", "Start queue"), async () =>
        {
            _status.Text = Pick("На экране форма. В очереди два сообщения.",
                "The form is open. Two messages are waiting.");
            var form = Toasts.ShowAsync<string, bool>(Pick("Принять правки?", "Accept edits?"), context =>
            {
                var accept = ButtonFor(Pick("Принять", "Accept"), true);
                accept.Click += (_, _) => context.Complete(true);
                return new StackPanel { Spacing = 8, Children = { Label(context.Input), accept } };
            });
            var first = Toasts.ShowAsync(Pick("1 • Первая версия", "1 • First version"));
            var last = Toasts.ShowAsync(Pick("2 • Новая версия", "2 • New version"));
            await form;
            _status.Text = Pick("Сначала новая версия, затем первая.", "New version first, then the original.");
            await Task.WhenAll(first, last);
            _status.Text = Pick("Показ завершён.", "Queue finished.");
        });
        return Pick(
            "Нажмите «Запустить очередь», затем «Принять» в уведомлении. Новая версия должна появиться перед первой.",
            "Select Start queue, then Accept in the toast. The new version should appear before the first one.");
    }
}
