namespace AppShell.Avalonia.SampleApp.Examples.RegionLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static RegionLabsFactory;

internal sealed class MailReader
{
    private readonly NavigationRegion _reader = new();
    private readonly TextBlock _status = Note("");
    private CancellationTokenSource? _pending;
    private int _cancelled;

    internal Control Create(bool delayed)
    {
        var host = Host(_reader, true);
        var open = Columns(ActionButton("A", () => OpenAsync("A", delayed)),
            ActionButton("B", () => OpenAsync("B", delayed)));
        var toolbar = Stack(Heading(Pick("Входящие", "Inbox")),
            delayed ? Columns(open, ActionButton("C", () => OpenAsync("C", true)), "2*,*") : open);
        var back = ActionButton(Pick("Назад", "Back"), () => _reader.GoBackAsync());
        back.IsEnabled = false;
        _reader.Changed += (_, snapshot) =>
        {
            back.IsEnabled = _reader.CanGoBack;
            if (snapshot.CurrentContent is null) _status.Text = Pick("Область чтения пуста.", "Reader is empty.");
        };
        _status.Text = delayed
            ? Pick("Быстро выберите A, B и C.", "Select A, B and C in quick succession.")
            : Pick("Выберите письмо, затем откройте вложение.", "Choose a message, then open its attachment.");
        host.DetachedFromVisualTree += (_, _) => _pending?.Cancel();
        return Layout(toolbar, host, Stack(back, _status));
    }

    private async Task OpenAsync(string id, bool delayed)
    {
        using var current = new CancellationTokenSource();
        var previous = _pending;
        _pending = current;
        try
        {
            previous?.Cancel();
            if (delayed)
            {
                _status.Text = Pick($"Загрузка {id}…", $"Loading {id}…");
                await Task.Delay(1300, current.Token);
            }

            var result = await _reader.ReplaceStackAsync(new ShellPageRequest(Message(id)), current.Token);
            if (current.IsCancellationRequested) return;
            _status.Text = result == NavigationResult.Completed
                ? delayed
                    ? Pick($"Открыто {id} · отменено запросов: {_cancelled}", $"Opened {id} · cancelled: {_cancelled}")
                    : Pick($"Письмо {id} заменило всю историю чтения.", $"Message {id} replaced the reader history.")
                : Pick("Открытие отклонено.", "Opening declined.");
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested)
        {
            _cancelled++;
        }
        finally
        {
            if (_pending == current) _pending = null;
        }
    }

    private ContentPage Message(string id)
    {
        var (subject, body, file) = id switch
        {
            "A" => (Pick("Поездка", "Trip"),
                Pick("Выезд в субботу с Центрального вокзала.", "Departure on Saturday from Central Station."),
                "09:20 → 10:45"),
            "B" => (Pick("Встреча", "Meeting"),
                Pick("Сверим план работ в переговорной.", "Let's review the plan in the meeting room."), "14:00 · B12"),
            _ => (Pick("Билеты", "Tickets"), Pick("Наши места в первом ряду.", "Our seats are in the first row."),
                "01 · 02")
        };
        return Page(Stack(Heading($"{id} · {subject}"), Note(body),
            ActionButton(Pick("Открыть вложение", "Open attachment"), () =>
                _reader.PushAsync(new ShellPageRequest(Page(Stack(Heading(subject), Note(file))))), true)));
    }
}
