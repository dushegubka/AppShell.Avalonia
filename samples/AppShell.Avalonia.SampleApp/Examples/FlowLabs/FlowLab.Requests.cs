namespace AppShell.Avalonia.SampleApp.Examples.FlowLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Results;

internal sealed partial class FlowLab
{
    private static async ValueTask<bool> WaitForSecondRequest(CancellationToken token)
    {
        // Keep the first opening pending until both callers have submitted their requests.
        await Task.Yield();
        return !token.IsCancellationRequested;
    }

    private ContentPage Picker()
    {
        var answers = Note(string.Empty);
        var picker = ShellPageTarget<int, string>.Create((_, context) => context, context =>
            Screen(Pick("Выбор участника", "Choose a member"),
                Pick($"Команда {context.Input} · один выбор для двух запросов",
                    $"Team {context.Input} · one selection for both requests"),
                ActionButton(Pick("Анна", "Anna"), () => context.CompleteAsync(Pick("Анна", "Anna"))),
                ActionButton(Pick("Олег", "Oleg"), () => context.CompleteAsync(Pick("Олег", "Oleg")), false)));
        return Screen(Pick("Два запроса", "Two requests"),
            Pick("Запустите оба запроса и выберите участника один раз. Сравните ответы A и B.",
                "Start both requests and choose a member once. Compare the answers for A and B."), answers,
            ActionButton(Pick("Запустить оба", "Start both"), async () =>
            {
                const int team = 7;
                var options = PageOptions.JoinDuplicates(("picker", team));
                answers.Text = Pick("А и Б ожидают выбора.", "Both callers are waiting for a choice.");
                var first = Nav.PushForResultAsync(picker, team, options);
                var second = Nav.PushForResultAsync(picker, team, options);
                var results = await Task.WhenAll(first, second);
                answers.Text = $"A · {Answer(results[0])}\nB · {Answer(results[1])}";
                _status.Text = ReferenceEquals(results[0], results[1])
                    ? Pick("Оба запроса получили один результат.", "Both requests received the same result.")
                    : Pick("Ответы получены отдельно.", "Separate answers received.");
            }));
    }

    private static string Answer(ShellPageResult<string> result) => result switch
    {
        ShellPageResult<string>.Completed answer => answer.Value,
        ShellPageResult<string>.NotOpened denied => denied.Reason.ToString(),
        _ => Pick("Отмена", "Cancelled")
    };

    private ContentPage Tickets() => Screen(Pick("Заявки", "Tickets"),
        Pick("Откройте заявку № 41. Два других перехода займут очередь. Проверьте, когда можно повторить запрос.",
            "Open ticket #41. Two other requests will fill the queue. Check when it is safe to retry."),
        ActionButton(Pick("Открыть заявку № 41", "Open ticket #41"), RequestTicket));

    private async Task RequestTicket()
    {
        const int requested = 41;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = Nav.PushAsync(new ShellPageRequest(async token =>
        {
            started.TrySetResult();
            return await release.Task.WaitAsync(token);
        }));
        await Task.WhenAny(started.Task, active);
        if (!started.Task.IsCompleted)
        {
            _status.Text = (await active).ToString();
            return;
        }

        var pending = Nav.ReplaceAsync(new ShellPageRequest(RetryPrompt(requested)));
        NavigationResult result;
        try
        {
            result = await Push(TicketDetails(requested));
        }
        finally
        {
            release.TrySetResult(new ShellPageContent(Screen(Pick("Поиск", "Search"),
                Pick("Загружаем заявки", "Loading tickets"))));
        }

        await Task.WhenAll(active, pending);
        _status.Text = result == NavigationResult.QueueFull
            ? Pick("QueueFull · заявка № 41 ожидает повтора", "QueueFull · ticket #41 is waiting for a retry")
            : result.ToString();
    }

    private ContentPage RetryPrompt(int requested)
    {
        var selected = requested;
        var selection = Note(Pick($"Выбрана заявка № {selected}", $"Selected ticket #{selected}"));
        return Screen(Pick("Очередь заполнена", "Queue full"),
            Pick("Смените выбор и повторите запрос, чтобы увидеть отказ. Вернитесь к заявке № 41 и повторите ещё раз.",
                "Change the selection and retry to see the cancellation. Select ticket #41 again and retry to open it."),
            selection,
            ActionButton(Pick("Повторить один раз", "Retry once"), async () =>
            {
                if (selected != requested)
                {
                    _status.Text = Pick("Выбор изменился. Повтор отменён.", "Selection changed. Retry cancelled.");
                    return;
                }

                var result = await Nav.ReplaceAsync(new ShellPageRequest(TicketDetails(requested)));
                _status.Text = result == NavigationResult.Completed
                    ? Pick("Повтор выполнен", "Retry completed")
                    : result.ToString();
            }),
            ActionButton(Pick("Сменить выбор", "Change selection"), () =>
            {
                selected = selected == requested ? 42 : requested;
                selection.Text = Pick($"Выбрана заявка № {selected}", $"Selected ticket #{selected}");
                return Task.CompletedTask;
            }, false));
    }

    private ContentPage TicketDetails(int number) => Screen(Pick($"Заявка № {number}", $"Ticket #{number}"),
        Pick("Настройка доступа · в работе", "Access setup · in progress"),
        ActionButton(Pick("К заявкам", "All tickets"), () => Nav.GoBackAsync()));
}
