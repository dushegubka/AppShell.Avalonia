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
        var empty = Stack(Heading(Pick("Выберите письмо", "Choose a message")),
            Note(Pick("A · Поездка   /   B · Встреча", "A · Trip   /   B · Meeting") +
                 (delayed ? Pick("   /   C · Билеты", "   /   C · Tickets") : "")));
        var reader = new Grid { Children = { host, empty } };
        var open = Columns(ActionButton("A", () => OpenAsync("A", delayed)),
            ActionButton("B", () => OpenAsync("B", delayed)));
        var toolbar = Stack(Note(delayed
                ? Pick("Нажмите A, B и C подряд. Через секунду откроется только последнее письмо.",
                    "Press A, B and C in quick succession. Only the last message should open after a second.")
                : Pick("Откройте вложение письма A, выберите B и нажмите «Назад». Проверьте, что A не вернулось.",
                    "Open the attachment in A, select B and press Back. Check that A stays closed.")),
            delayed ? Columns(open, ActionButton("C", () => OpenAsync("C", true)), "2*,*") : open);
        var back = ActionButton(Pick("Назад", "Back"), () => _reader.GoBackAsync());
        back.IsEnabled = false;
        _reader.Changed += (_, snapshot) =>
        {
            back.IsEnabled = snapshot.CurrentContent is not null && _reader.CanGoBack;
            empty.IsVisible = snapshot.CurrentContent is null;
            if (empty.IsVisible) _status.Text = Pick("Выберите следующее письмо.", "Choose another message.");
        };
        _status.Text = delayed
            ? Pick("Загрузка занимает 1,3 секунды.", "Each request takes 1.3 seconds.")
            : Pick("Открываем письмо A…", "Opening message A…");
        if (!delayed)
        {
            host.Loaded += async (_, _) =>
            {
                if (_reader.Current.CurrentContent is null) await OpenAsync("A", false);
            };
        }

        host.DetachedFromVisualTree += (_, _) => _pending?.Cancel();
        return Layout(toolbar, reader, Stack(back, _status));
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
                    : Pick($"В истории только письмо {id}.", $"Only message {id} is in the reader history.")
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
