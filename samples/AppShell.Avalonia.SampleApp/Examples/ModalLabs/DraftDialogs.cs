namespace AppShell.Avalonia.SampleApp.Examples.ModalLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using static ModalUi;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class DraftDialogs
{
    internal static Control Project(OverlayContext<string, string> parent)
    {
        var title = new TextBox { Text = parent.Input, PlaceholderText = Pick("Название", "Name") };
        var description = new TextBox
            { Text = Pick("Обновление сайта", "Website update"), PlaceholderText = Pick("Описание", "Description") };
        string[] members = [Pick("Мария", "Maria")];
        var team = Label(string.Join(", ", members));
        return Panel(Pick("Новый проект", "New project"), title, description, team,
            Run(Pick("Выбрать участников", "Choose members"), ChooseAsync, false),
            ActionButton(Pick("Создать", "Create"),
                () => parent.Complete($"{title.Text} · {description.Text}\n{team.Text}"), true),
            ActionButton(Pick("Отмена", "Cancel"), parent.Cancel));

        async Task ChooseAsync()
        {
            var answer = await parent.ShowChildAsync<string[], string[]>(members.ToArray(), Members);
            if (answer is OverlayResult<string[]>.Completed selected)
            {
                members = selected.Value;
                team.Text = members.Length == 0
                    ? Pick("Команда пока пуста", "No members yet")
                    : string.Join(", ", members);
            }
        }
    }

    private static Control Members(OverlayContext<string[], string[]> child)
    {
        string[] directory =
            [Pick("Мария", "Maria"), Pick("Андрей", "Andrew"), Pick("Зоя", "Zoe"), Pick("Борис", "Boris")];
        var choices = new StackPanel();
        foreach (var name in directory)
        {
            choices.Children.Add(new CheckBox { Content = name, IsChecked = child.Input.Contains(name) });
        }

        return Panel(Pick("Команда", "Team"), choices,
            ActionButton(Pick("Применить", "Apply"),
                () => child.Complete(choices.Children.OfType<CheckBox>().Where(box => box.IsChecked == true)
                    .Select(box => (string)box.Content!).ToArray()), true),
            ActionButton(Pick("Отмена", "Cancel"), child.Cancel));
    }

    internal static Control Waybill(OverlayContext<string, string> parent)
    {
        var address = Label(parent.Input);
        return Panel(Pick("Накладная № 45", "Waybill #45"),
            Label(Pick("Бумага × 3\nПапка × 2\nМаркеры × 6", "Paper × 3\nFolder × 2\nMarkers × 6")), address,
            Run(Pick("Сменить адрес", "Change address"), async () =>
            {
                if (await parent.ShowChildAsync<string, string>(address.Text!, Addresses) is
                    OverlayResult<string>.Completed chosen)
                {
                    address.Text = chosen.Value;
                }
            }, false), ActionButton(Pick("Сохранить", "Save"), () => parent.Complete(address.Text!), true),
            ActionButton(Pick("Отмена", "Cancel"), parent.Cancel));
    }

    private static Control Addresses(OverlayContext<string, string> child) =>
        Panel(Pick("Адресная книга", "Address book"),
            Label(Pick($"Сейчас · {child.Input}", $"Current · {child.Input}")),
            ActionButton(Pick("Лесная, 12", "12 Forest Street"),
                () => child.Complete(Pick("Лесная, 12", "12 Forest Street"))),
            ActionButton(Pick("Садовая, 7", "7 Garden Street"),
                () => child.Complete(Pick("Садовая, 7", "7 Garden Street"))),
            ActionButton(Pick("Отмена", "Cancel"), child.Cancel));

    internal static Control Invoice(OverlayContext<string, string> parent)
    {
        var total = new NumericUpDown { Minimum = 0, Maximum = 1000000, Value = 12000, Increment = 500 };
        var rate = Label(parent.Input);
        return Panel(Pick("Счёт № 117", "Invoice #117"), Label(Pick("Сумма, ₽", "Amount, ₽")), total, rate,
            Run(Pick("Выбрать ставку", "Choose rate"), async () =>
            {
                var answer = await parent.ShowChildAsync<decimal, string>(total.Value ?? 0, child =>
                        Panel(Pick("Ставка", "Rate"),
                            Label(Pick($"Сумма · {child.Input:N0} ₽", $"Amount · ₽{child.Input:N0}")),
                            ActionButton("10 %", () => child.Complete(Pick("Ставка 10 %", "Rate 10%"))),
                            ActionButton("20 %", () => child.Complete(Pick("Ставка 20 %", "Rate 20%"))),
                            ActionButton(Pick("Отмена", "Cancel"), child.Cancel)), ModalPresentation.Dialog,
                    ParentModalVisibility.KeepVisible);
                if (answer is OverlayResult<string>.Completed selected)
                {
                    rate.Text = selected.Value;
                }
            }, false), ActionButton(Pick("Сохранить", "Save"), () => parent.Complete(rate.Text!), true),
            ActionButton(Pick("Отмена", "Cancel"), parent.Cancel));
    }

    internal static Control Delivery(OverlayContext<string, string> parent)
    {
        var address = Label(parent.Input);
        var status = Label(Pick("Сначала попробуем оставить накладную на экране.",
            "First try to keep the waybill visible."));
        return Panel(Pick("Доставка", "Delivery"), address, status, Run(Pick("Адресная книга", "Address book"),
                async () =>
                {
                    var answer = await parent.ShowChildAsync<string, string>(address.Text!, Addresses,
                        ModalPresentation.Dialog,
                        ParentModalVisibility.KeepVisible);
                    if (answer is OverlayResult<string>.Closed(OverlayDismissal.UnsupportedPresentation))
                    {
                        status.Text = Pick("UnsupportedPresentation · Вторая попытка со скрытой накладной",
                            "UnsupportedPresentation · Retried with the waybill hidden");
                        answer = await parent.ShowChildAsync<string, string>(address.Text!, Addresses,
                            ModalPresentation.Dialog,
                            ParentModalVisibility.Hide);
                    }
                    else
                    {
                        status.Text = Pick("Одна попытка · накладная осталась видимой",
                            "One attempt · Waybill stayed visible");
                    }

                    if (answer is OverlayResult<string>.Completed selected)
                    {
                        address.Text = selected.Value;
                    }
                }, false), ActionButton(Pick("Сохранить", "Save"), () => parent.Complete(address.Text!), true),
            ActionButton(Pick("Отмена", "Cancel"), parent.Cancel));
    }
}
