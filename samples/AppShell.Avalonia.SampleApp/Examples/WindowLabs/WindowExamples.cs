namespace AppShell.Avalonia.SampleApp.Examples.WindowLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Pages;
using static LabPane;

internal static class WindowExamples
{
    internal static void Report(LabPane pane, bool secondary)
    {
        pane.Body.Children.Add(Guide(secondary
            ? Pick("Покажите уведомление в B, затем сразу в A. В отчётах путь к файлу виден на 5 секунд дольше.",
                "Show a notification in B, then immediately in A. The report path stays visible five seconds longer.")
            : Pick("Откройте B. Покажите уведомление сначала в B, затем в A и сравните, когда они исчезнут.",
                "Open B. Show a notification in B, then in A. Compare when they disappear.")));
        var path = secondary
            ? Pick("Отчёты / Продажи за ноябрь.pdf", "Reports / November sales.pdf")
            : Pick("Проекты / Смета.pdf", "Projects / Estimate.pdf");
        pane.Body.Children.Add(Label(Pick(
            $"Уведомления по умолчанию · {pane.Session.DefaultToastDuration.TotalSeconds:0} с",
            $"Default toast duration · {pane.Session.DefaultToastDuration.TotalSeconds:0} s")));
        pane.Body.Children.Add(Label(path));
        var feedback = Label("");
        var show = new Button
        {
            Content = Pick("Показать уведомление", "Show notification"),
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch,
            Classes = { "primary" }
        };
        show.Click += async (_, _) => await ShowAsync();
        pane.Body.Children.Add(show);
        pane.Body.Children.Add(feedback);

        async Task ShowAsync()
        {
            show.IsEnabled = false;
            feedback.Text = Pick("Уведомление на экране", "Notification on screen");
            try
            {
                await pane.Session.Toasts.ShowAsync(Pick($"Сохранено: {path}", $"Saved: {path}"));
                feedback.Text = Pick("Уведомление закрыто", "Notification dismissed");
            }
            finally
            {
                show.IsEnabled = true;
            }
        }
    }

    internal static void Document(LabPane pane, bool secondary)
    {
        pane.Body.Children.Add(Guide(secondary
            ? Pick("Откройте приложение, вернитесь к договору и закройте B. Расчёт в A останется открытым.",
                "Open the appendix, go back to the contract, then close B. The breakdown in A stays open.")
            : Pick("Откройте расчёт затрат. Затем откройте договор в B и сравните документы.",
                "Open the cost breakdown, then open the contract in B to compare the documents.")));
        var navigator = pane.Session.Navigation;
        var title = secondary ? Pick("Приложение № 1", "Appendix 1") : Pick("Расчёт затрат", "Cost breakdown");
        pane.Body.Children.Add(Label(secondary
            ? Pick("Договор № 128 · Поставка оборудования", "Contract 128 · Equipment supply")
            : Pick("Смета № 48 · Итого 156 000 ₽", "Estimate 48 · Total 156,000 ₽")));
        pane.Body.Children.Add(ActionButton(title, OpenDetails, true));

        async void OpenDetails()
        {
            var details = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    Label(title),
                    Label(secondary
                        ? Pick("Срок поставки — 14 дней со дня оплаты.", "Delivery is due 14 days after payment.")
                        : Pick("Оборудование · 140 000 ₽\nДоставка · 16 000 ₽",
                            "Equipment · 140,000 ₽\nDelivery · 16,000 ₽")),
                    Guide(secondary
                        ? Pick("Вернитесь к договору и закройте B. Проверьте, где осталась смета в A.",
                            "Go back to the contract and close B. Check which page is still open in A.")
                        : Pick("Откройте B и перейдите к приложению. После закрытия B этот расчёт останется на экране.",
                            "Open B and go to the appendix. After closing B, this breakdown stays on screen.")),
                    ActionButton(
                        secondary ? Pick("К договору", "Back to contract") : Pick("К смете", "Back to estimate"),
                        async () => await navigator.GoBackAsync())
                }
            };
            await navigator.PushAsync(new ShellPageRequest(Page(details)));
        }
    }

    internal static void Monitor(LabPane pane, bool secondary, PaneFocus focus, bool desktop)
    {
        pane.Body.Children.Add(Guide(desktop
            ? Pick("Переключайтесь между окнами A и B. Счётчик кадров растёт только в активном окне.",
                "Switch between windows A and B. Only the active window should receive new frames.")
            : Pick("Нажмите «Включить поток» в другой сессии. Первый счётчик остановится до возврата.",
                "Select Start stream in the other session. The first counter pauses until you switch back.")));
        var lifecycle = new ShellLifecycle();
        var state = Label(Pick("Пауза", "Paused"));
        var count = Label(Pick("Получено кадров: 0", "Frames received: 0"));
        var progress = new ProgressBar { Maximum = 20, Height = 8 };
        var frames = 0;
        var stream = LifecycleOperation.Create(async token =>
        {
            state.Text = Pick("Идёт приём", "Streaming");
            try
            {
                using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
                while (await timer.WaitForNextTickAsync(token))
                {
                    frames++;
                    count.Text = Pick($"Получено кадров: {frames}", $"Frames received: {frames}");
                    progress.Value = frames % 21;
                }
            }
            finally
            {
                state.Text = Pick("Пауза", "Paused");
            }
        }).While(s => s.IsActive && s.IsWindowActive && focus.Secondary == secondary);
        stream.ReevaluateOn(focus, nameof(PaneFocus.Secondary));
        if (!desktop)
        {
            pane.Body.Children.Add(ActionButton(Pick("Включить поток", "Start stream"), () => focus.Select(secondary)));
        }

        lifecycle.Add(stream);
        AppShell.SetLifecycle(pane.RootPage, lifecycle);
        pane.Body.Children.Add(state);
        pane.Body.Children.Add(progress);
        pane.Body.Children.Add(count);
    }
}
