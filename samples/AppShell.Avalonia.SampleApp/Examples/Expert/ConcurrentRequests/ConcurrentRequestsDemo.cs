namespace AppShell.Avalonia.SampleApp.Examples.Expert.ConcurrentRequests;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static global::AppShell.Avalonia.SampleApp.Examples.RegionLabs.RegionLabsFactory;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class ConcurrentRequestsDemo : UserControl, IAsyncDisposable
{
    private readonly AppShellSession _session = new();
    private readonly NavigationRegion _reader = new();
    private readonly TextBlock _link = Heading(Pick("Ссылка · /tickets/42", "Link · /tickets/42"));
    private readonly TextBlock _user = Heading(Pick("Пользователь · нет запроса", "User · No request"));

    private readonly TextBlock _hint = Note(Pick(
        "Откройте ссылку и выберите заявку, пока ссылка загружается.",
        "Open the link, then choose a ticket while it loads."));

    private readonly Button _start;
    private readonly Button _same;
    private readonly Button _other;
    private readonly Button _continue;
    private readonly Button _cancel;
    private readonly Button _back;
    private TaskCompletionSource? _ready;
    private CancellationTokenSource? _cancellation;
    private bool _disposed;
    private bool _submitted;
    private bool _moving = true;

    internal ConcurrentRequestsDemo()
    {
        _reader.Links.MapRoute<int>("/tickets/{id:int}", (id, ct) => OpenTicketAsync(id, ct));
        _start = ActionButton(Pick("Открыть ссылку", "Open link"), OpenLinkAsync, true);
        _same = ActionButton(Pick("Открыть заявку 42", "Open ticket 42"), () => ClickTicketAsync(42));
        _other = ActionButton(Pick("Открыть заявку 73", "Open ticket 73"), () => ClickTicketAsync(73));
        _continue = ActionButton(Pick("Продолжить", "Continue"), () => FinishAsync(false), true);
        _cancel = ActionButton(Pick("Отменить ссылку", "Cancel link"), () => FinishAsync(true));
        _back = ActionButton(Pick("На страницу назад", "Back one page"), BackAsync);
        var host = Host(_reader);
        host.PageTransition = null;
        host.MinHeight = 120;
        host.Loaded += async (_, _) =>
        {
            await _reader.ReplaceStackAsync(new ShellPageRequest(Page(Stack(
                Heading(Pick("Список заявок", "Ticket list")),
                Note(Pick("42 · Доставка", "42 · Delivery")),
                Note(Pick("73 · Возврат", "73 · Returns"))))));
            _moving = false;
            UpdateButtons();
        };
        var controls = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                _hint, _link, _start, _user, Columns(_same, _other), Columns(_continue, _cancel)
            }
        };
        var section = new ShellSection
        {
            Id = "ticket-requests",
            Header = Pick("Заявки", "Tickets"),
            Content = Page(Layout(controls, host, _back))
        };
        NavigationPage.SetHasNavigationBar(section, false);
        Shell.SetIsNavigationVisible(section, false);
        Content = new Shell
        {
            IsAdaptive = false, Session = _session, HandleSystemBack = false, Items = { section }, SelectedIndex = 0
        };
        UpdateButtons();
    }

    private async Task OpenLinkAsync()
    {
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        _submitted = false;
        _link.Text = Pick("Ссылка · /tickets/42", "Link · /tickets/42");
        _user.Text = Pick("Пользователь · нет запроса", "User · No request");
        UpdateButtons();
        try
        {
            var uri = new Uri("/tickets/42", UriKind.Relative);
            var outcome = await _reader.Links.OpenDetailedAsync(uri, cancellation.Token);
            _link.Text = Pick($"Ссылка · {outcome.Status}", $"Link · {outcome.Status}");
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            _link.Text = Pick("Ссылка · отменена", "Link · Cancelled");
        }
        finally
        {
            _cancellation = null;
            _ready = null;
            UpdateButtons();
        }
    }

    private Task<NavigationResult> OpenTicketAsync(int id, CancellationToken ct)
    {
        return _reader.PushAsync(new ShellPageRequest(async token =>
        {
            if (id == 42)
            {
                _hint.Text = Pick("Загрузка заявки 42. Выберите заявку для второго перехода.",
                    "Loading ticket 42. Choose a ticket for the second request.");
                _ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                UpdateButtons();
                await _ready.Task.WaitAsync(token);
            }

            var title = id == 42
                ? Pick("Заявка 42 · Доставка", "Ticket 42 · Delivery")
                : Pick("Заявка 73 · Возврат", "Ticket 73 · Returns");
            var detail = id == 42
                ? Pick("Покупатель просит перенести доставку на пятницу.", "The customer wants delivery on Friday.")
                : Pick("Покупатель вернул товар без упаковки.", "The customer returned an unpackaged item.");
            return new ShellPageContent(Page(Stack(Heading(title), Note(detail))));
        })
        {
            Options = new PageOptions
            {
                Key = new ShellPageKey(id),
                DuplicatePolicy = ShellPageDuplicatePolicy.Ignore
            }
        }, ct);
    }

    private async Task ClickTicketAsync(int id)
    {
        _submitted = true;
        _moving = true;
        _user.Text = Pick($"Пользователь · заявка {id}", $"User · Ticket {id}");
        _hint.Text = Pick("Второй запрос ждёт завершения первого. Продолжите или отмените открытие ссылки.",
            "The second request is waiting. Continue or cancel the link.");
        UpdateButtons();
        NavigationResult result;
        try
        {
            result = await OpenTicketAsync(id, CancellationToken.None);
        }
        catch (OperationCanceledException) when (_disposed)
        {
            return;
        }

        _moving = false;
        _user.Text = Pick($"Пользователь · {result} · № {id}", $"User · {result} · #{id}");
        if (result == NavigationResult.Ignored)
        {
            _hint.Text = Pick("Ключ 42 уже занят. Повтор пропущен. Продолжите или отмените ссылку.",
                "Key 42 is already in use. Duplicate ignored. Continue or cancel the link.");
        }

        UpdateButtons();
    }

    private Task FinishAsync(bool cancel)
    {
        var ready = _ready;
        _ready = null;
        UpdateButtons();
        if (cancel)
        {
            _cancellation?.Cancel();
        }
        else
        {
            ready?.TrySetResult();
        }

        return Task.CompletedTask;
    }

    private async Task BackAsync()
    {
        _moving = true;
        UpdateButtons();
        await _reader.GoBackAsync();
        _moving = false;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var loading = _cancellation is not null;
        var waiting = _ready is not null;
        if (_disposed) return;
        if (!loading)
        {
            _hint.Text = _reader.CanGoBack
                ? Pick("Вернитесь назад, чтобы увидеть предыдущую страницу.", "Go back to see the previous page.")
                : Pick("Откройте ссылку и выберите заявку, пока ссылка загружается.",
                    "Open the link, then choose a ticket while it loads.");
        }

        _start.IsEnabled = !loading && !_reader.CanGoBack && !_moving;
        _same.IsEnabled = _other.IsEnabled = waiting && !_submitted;
        _cancel.IsEnabled = _continue.IsEnabled = waiting && _submitted;
        _back.IsEnabled = !loading && _reader.CanGoBack && !_moving;
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _cancellation?.Cancel();
        await _session.DisposeAsync();
    }
}
