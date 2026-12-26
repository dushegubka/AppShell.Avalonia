namespace AppShell.Avalonia.SampleApp.Examples.Expert.JobCenter;

using global::Avalonia;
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
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class JobCenterDemo : UserControl, IAsyncDisposable
{
    private static readonly int[] Stock =
        [12, 3, 8, 2, 6, 9, 0, 4, 18, 11, 7, 5, 21, 6, 2, 13, 16, 9, 1, 7, 10, 5, 3, 14];

    private readonly AppShellSession _session = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Button _start = Action(Pick("Запустить обе", "Start both"), true);
    private readonly Button _cancel = Action(Pick("Отменить проверку", "Cancel check"));
    private readonly Button _retry = Action(Pick("Повторить проверку", "Retry check"));
    private readonly Button _report = Action(Pick("Посмотреть отчёт", "View report"));
    private readonly TextBlock _countStatus = Note(Pick("Количество • ожидает запуска", "Unit count • ready"));
    private readonly TextBlock _checkStatus = Note(Pick("Остаток меньше 5 • ожидает запуска", "Stock below 5 • ready"));

    private readonly TextBlock _instruction = Note(Pick(
        "Запустите обе операции. Отмените проверку, пока идёт подсчёт, затем повторите её.",
        "Start both jobs. Cancel the stock check while the count runs, then retry it."));

    private CancellationTokenSource? _check;
    private Task<int> _count = Task.FromResult(0);
    private int _attempt;
    private int _units;
    private int _low;

    internal JobCenterDemo()
    {
        _cancel.IsVisible = false;
        _retry.IsVisible = false;
        _report.IsVisible = false;
        _start.Click += async (_, _) => await RunSafelyAsync(StartAsync);
        _cancel.Click += (_, _) => _check?.Cancel();
        _retry.Click += async (_, _) => await RunSafelyAsync(RunCheckAsync);
        _report.Click += async (_, _) => await RunSafelyAsync(OpenReportAsync);

        var commands = new WrapPanel { Children = { _start, _cancel, _retry, _report } };
        var dashboard = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                Heading(Pick("Склад • 24 товара", "Warehouse • 24 products")),
                _instruction, commands, _countStatus, _checkStatus,
                Note(Pick("Остатки по позициям", "Units per product")),
                Note(string.Join("   ·   ", Stock))
            }
        };
        var home = Page(Pick("Задачи", "Jobs"), dashboard);
        var section = new ShellSection
            { Id = "inventory", Header = home.Header, Content = home, PageTransition = null };
        Shell.SetIsNavigationVisible(section, false);
        NavigationPage.SetHasNavigationBar(section, false);
        var shell = new Shell
            { HandleSystemBack = false, IsAdaptive = false, Session = _session, PageTransition = null };
        shell.Items.Add(section);
        shell.SelectedIndex = 0;
        var host = new AppShellOverlayHost
        {
            Session = _session, Content = shell, MaxVisibleToasts = 2,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            MinHeight = 510, ClipToBounds = true
        };
        Content = new ScrollViewer
        {
            Content = new Border
            {
                CornerRadius = new CornerRadius(14), ClipToBounds = true,
                BorderThickness = new Thickness(1), BorderBrush = Brush.Parse("#DDE1F7"), Child = host
            }
        };
    }

    private static ContentPage Page(string title, Control body)
    {
        var page = new ContentPage
        {
            Header = title,
            Content = new Border { Background = Brushes.White, Padding = new Thickness(14), Child = body }
        };
        NavigationPage.SetHasNavigationBar(page, false);
        return page;
    }

    private static TextBlock Note(string text) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#404560")
    };

    private static TextBlock Heading(string text)
    {
        var label = Note(text);
        label.FontWeight = FontWeight.SemiBold;
        label.FontSize = 19;
        label.Foreground = Brush.Parse("#4238A8");
        return label;
    }

    private static Button Action(string caption, bool primary = false)
    {
        var button = new Button { Content = caption, MinHeight = 40, Margin = new Thickness(0, 0, 6, 4) };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        return button;
    }

    private async Task StartAsync()
    {
        _start.IsEnabled = false;
        _report.IsVisible = false;
        _attempt = 0;
        _count = ProcessAsync(new ToastKey("units"), Pick("Подсчёт", "Count units"), _countStatus,
            static quantity => quantity, 110, _lifetime.Token);
        await RunCheckAsync();
    }

    private async Task RunCheckAsync()
    {
        _retry.IsVisible = false;
        _cancel.IsVisible = true;
        _attempt++;
        _instruction.Text = Pick($"Проверка • попытка {_attempt}. Отмена затронет только проверку.",
            $"Attempt {_attempt}. Cancel stops only the stock check.");
        using var check = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _check = check;
        try
        {
            _low = await ProcessAsync(new ToastKey("low-stock"), Pick("Проверка", "Check stock"), _checkStatus,
                static quantity => quantity < 5 ? 1 : 0, 140, check.Token);
        }
        catch (OperationCanceledException) when (check.IsCancellationRequested)
        {
            _checkStatus.Text = Pick("Проверка отменена", "Check cancelled");
            _instruction.Text = Pick("Нажмите «Повторить проверку». Подсчёт не начнётся заново.",
                "Select Retry check. The original count keeps its progress.");
            _retry.IsVisible = true;
            return;
        }
        finally
        {
            _check = null;
            _cancel.IsVisible = false;
        }

        _units = await _count;
        if (!_lifetime.IsCancellationRequested)
        {
            await ShowReportAsync();
        }
    }

    private async Task RunSafelyAsync(Func<Task> run)
    {
        try
        {
            await run();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // Leaving the example cancels the entire batch.
        }
    }

    private async Task<int> ProcessAsync(ToastKey key, string title, TextBlock status, Func<int, int> contribution,
        int delay, CancellationToken token)
    {
        var total = 0;
        using var display = CancellationTokenSource.CreateLinkedTokenSource(token);
        var closed = _session.Toasts.ShowAsync(key, title, TimeSpan.FromMinutes(1), display.Token);
        try
        {
            status.Text = $"{title} • 0 / {Stock.Length}";
            for (var index = 0; index < Stock.Length; index++)
            {
                await Task.Delay(delay, token);
                token.ThrowIfCancellationRequested();
                total += contribution(Stock[index]);
                var completed = index + 1;
                status.Text = $"{title} • {completed} / {Stock.Length}";
                if (!closed.IsCompleted)
                {
                    await _session.Toasts.UpdateAsync(key, status.Text, progress: completed / (double)Stock.Length,
                        cancellationToken: token);
                }
            }

            status.Text = Pick($"{title} • итог {total}", $"{title} • result {total}");
            return total;
        }
        finally
        {
            display.Cancel();
            try
            {
                await closed;
            }
            catch (OperationCanceledException) when (display.IsCancellationRequested)
            {
                // A notification ends with its own operation.
            }
        }
    }

    private async Task ShowReportAsync()
    {
        _instruction.Text = Pick("Обе задачи завершены. Откройте итоги в уведомлении.",
            "Both jobs finished. Open the results from the notification.");
        var title = Pick("Отчёт по складу готов", "Inventory report ready");
        var result = await _session.Toasts.ShowAsync<string, bool>(title, context =>
        {
            var open = Action(Pick("Открыть итоги", "Open results"), true);
            open.Click += (_, _) => context.Complete(true);
            return new StackPanel { Spacing = 8, Children = { Note(context.Input), open } };
        }, cancellationToken: _lifetime.Token);
        if (_lifetime.IsCancellationRequested)
        {
            return;
        }

        _start.IsEnabled = true;
        _report.IsVisible = true;
        _instruction.Text = Pick("Откройте отчёт или запустите обе операции ещё раз.",
            "View the report or start both jobs again.");
        if (result is OverlayResult<bool>.Completed { Value: true })
        {
            await OpenReportAsync();
        }
    }

    private async Task OpenReportAsync()
    {
        _report.IsEnabled = false;
        try
        {
            var title = Pick("Отчёт по складу", "Inventory report");
            var back = Action(Pick("Назад к задачам", "Back to jobs"), true);
            back.Click += async (_, _) => await RunSafelyAsync(() => _session.Navigation.GoBackAsync());
            var details = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    Heading(title),
                    Note(Pick($"Всего • {_units} шт.", $"Total • {_units} units")),
                    Note(Pick($"Остаток меньше 5 • {_low} товаров", $"Below 5 units • {_low} products")),
                    Note(Pick($"Попыток проверки • {_attempt}", $"Check attempts • {_attempt}")),
                    Note(Pick("Позиции для пополнения", "Products to replenish")),
                    Note(string.Join("   ·   ", Stock.Select((quantity, index) => (quantity, index))
                        .Where(row => row.quantity < 5)
                        .Select(row => $"#{row.index + 1:00} ({row.quantity})"))),
                    back
                }
            };
            await _session.Navigation.PushAsync(new ShellPageRequest(Page(title, details)));
        }
        finally
        {
            _report.IsEnabled = true;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        await _session.DisposeAsync();
    }
}
