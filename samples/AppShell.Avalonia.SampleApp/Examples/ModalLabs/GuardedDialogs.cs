namespace AppShell.Avalonia.SampleApp.Examples.ModalLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Results;
using static ModalUi;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class GuardedDialogs
{
    internal static Control Request(OverlayContext<string, string> context)
    {
        var writing = false;
        var field = new TextBox { Text = context.Input };
        var status = Label(Pick("Во время записи попробуйте закрыть форму.", "Try closing the form while saving."));
        context.Dismissal!.CanDismissAsync = _ =>
        {
            if (writing)
            {
                status.Text = Pick("Закрытие отклонено · идёт запись", "Close blocked · Saving in progress");
            }

            return ValueTask.FromResult(!writing);
        };
        return Panel(Pick("Заявка № 28", "Request #28"), field, status, Run(Pick("Сохранить", "Save"), async () =>
        {
            writing = true;
            field.IsReadOnly = true;
            status.Text = Pick("Сохраняем… Попробуйте нажать «Закрыть».", "Saving… Try pressing Close.");
            await Task.Delay(TimeSpan.FromSeconds(4));
            writing = false;
            context.Complete(field.Text ?? "");
        }), ActionButton(Pick("Закрыть", "Close"), context.Cancel));
    }

    internal static Control Address(OverlayContext<string, string> context)
    {
        var field = new TextBox { Text = context.Input };
        var hint = Label(Pick("Измените адрес и попробуйте закрыть форму.",
            "Change the address and try to close the form."));
        var close = ActionButton(Pick("Закрыть", "Close"), context.Cancel);
        context.Dismissal!.CanDismissAsync = async request =>
        {
            if (field.Text == context.Input)
            {
                return true;
            }

            close.IsEnabled = false;
            var discard =
                await request.ConfirmAsync(Pick("Отменить изменения адреса?", "Discard your address changes?"));
            if (!discard)
            {
                hint.Text = Pick("Правки остались в форме. Сохраните адрес или повторите закрытие.",
                    "Edits kept. Save the address or try closing again.");
                close.IsEnabled = true;
            }

            return discard;
        };
        return Panel(Pick("Адрес доставки", "Delivery address"), field, hint,
            ActionButton(Pick("Сохранить", "Save"), () => context.Complete(field.Text ?? ""), true), close);
    }

    internal static Control Delivery(OverlayContext<string, string> context)
    {
        string[] cities = [Pick("Казань", "Kazan"), Pick("Ижевск", "Izhevsk"), Pick("Пермь", "Perm")];
        var city = new ComboBox
        {
            ItemsSource = cities,
            PlaceholderText = Pick("Выберите город", "Choose a city"),
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch
        };
        var points = new ListBox { Height = 96, IsVisible = false };
        var state = Label(Pick("Смените город до загрузки списка или закройте форму.",
            "Switch cities before the list loads or close the form."));
        var apply = ActionButton(Pick("Выбрать", "Select"),
            () => context.Complete($"{city.SelectedItem} · {points.SelectedItem}"), true);
        apply.IsEnabled = false;
        points.SelectionChanged += (_, _) => apply.IsEnabled = points.SelectedItem is string;
        CancellationTokenSource? active = null;
        var form = Panel(Pick("Пункт выдачи", "Pickup location"), city, state, points, apply,
            ActionButton(Pick("Закрыть", "Close"), context.Cancel));
        form.DetachedFromVisualTree += (_, _) => active?.Cancel();
        city.SelectionChanged += async (_, _) =>
        {
            active?.Cancel();
            var index = city.SelectedIndex;
            points.IsVisible = false;
            points.ItemsSource = null;
            apply.IsEnabled = false;
            if (index < 0)
            {
                state.Text = Pick("Выберите город", "Choose a city");
                return;
            }

            using var request = new CancellationTokenSource();
            active = request;
            state.Text = Pick("Загружаем пункты…", "Loading locations…");
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(2), request.Token);
                string[] addresses = index switch
                {
                    0 => [Pick("Баумана, 10", "10 Bauman Street"), Pick("Кремлёвская, 3", "3 Kremlin Street")],
                    1 => [Pick("Пушкинская, 22", "22 Pushkin Street"), Pick("Удмуртская, 5", "5 Udmurt Street")],
                    _ => [Pick("Карпинского, 40", "40 Karpinsky Street"), Pick("Пермская, 18", "18 Perm Street")]
                };
                points.ItemsSource = addresses;
                points.IsVisible = true;
                state.Text = Pick($"Пункты выдачи · {cities[index]}", $"Pickup locations · {cities[index]}");
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
                // При смене города или закрытии формы ответ больше не нужен.
            }
            finally
            {
                if (active == request)
                {
                    active = null;
                }
            }
        };
        return form;
    }
}
