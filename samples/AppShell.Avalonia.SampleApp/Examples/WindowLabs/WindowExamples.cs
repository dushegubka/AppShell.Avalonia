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
        var path = secondary
            ? Pick("Отчёты / Продажи за ноябрь.pdf", "Reports / November sales.pdf")
            : Pick("Проекты / Смета.pdf", "Projects / Estimate.pdf");
        pane.Body.Children.Add(Label(Pick(
            $"Уведомления по умолчанию · {pane.Session.DefaultToastDuration.TotalSeconds:0} с",
            $"Default toast duration · {pane.Session.DefaultToastDuration.TotalSeconds:0} s")));
        pane.Body.Children.Add(Label(path));
        pane.Body.Children.Add(ActionButton(Pick("Показать уведомление", "Show notification"),
            () => pane.Session.Toasts.Notify(Pick($"Сохранено: {path}", $"Saved: {path}")), true));
    }

    internal static void Document(LabPane pane, bool secondary)
    {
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
                    ActionButton(
                        secondary ? Pick("К договору", "Back to contract") : Pick("К смете", "Back to estimate"),
                        async () => await navigator.GoBackAsync())
                }
            };
            await navigator.PushAsync(new ShellPageRequest(Page(details)));
        }
    }

    internal static void Monitor(LabPane pane, bool secondary, PaneFocus? focus)
    {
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
        }).While(s => s.IsActive && s.IsWindowActive && (focus is null || focus.Secondary == secondary));
        if (focus is not null)
        {
            stream.ReevaluateOn(focus, nameof(PaneFocus.Secondary));
            pane.Body.Children.Add(ActionButton(Pick("Включить поток", "Start stream"), () => focus.Select(secondary)));
        }

        lifecycle.Add(stream);
        AppShell.SetLifecycle(pane.RootPage, lifecycle);
        pane.Body.Children.Add(state);
        pane.Body.Children.Add(progress);
        pane.Body.Children.Add(count);
    }
}
