namespace AppShell.Avalonia.SampleApp.Examples.ModalLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Results;
using static ModalUi;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class SupplierDialogs
{
    internal static Control Request(OverlayContext<string, string> request)
    {
        var supplier = Label(request.Input);
        return Panel(Pick("Заявка на закупку", "Purchase request"),
            Label(Pick("Офисная мебель · 12 шт.", "Office furniture · 12 units")), supplier,
            Run(Pick("Справочник поставщиков", "Supplier directory"), async () =>
            {
                var answer = await request.ShowChildAsync<string, string>(supplier.Text!, Directory);
                if (answer is OverlayResult<string>.Completed selected)
                {
                    supplier.Text = selected.Value;
                }
            }, false), ActionButton(Pick("Сохранить", "Save"), () => request.Complete(supplier.Text!), true),
            ActionButton(Pick("Отмена", "Cancel"), request.Cancel));
    }

    private static Control Directory(OverlayContext<string, string> directory)
    {
        var choices = new ListBox { Items = { Pick("Линия", "Line"), Pick("Мастерская", "Workshop") }, Height = 122 };
        choices.SelectedItem = directory.Input;
        var accept = ActionButton(Pick("Выбрать", "Select"), () => directory.Complete((string)choices.SelectedItem!),
            true);
        accept.IsEnabled = choices.SelectedItem is string;
        choices.SelectionChanged += (_, _) => accept.IsEnabled = choices.SelectedItem is string;
        return Panel(Pick("Поставщики", "Suppliers"), choices, Run(Pick("Новый поставщик", "New supplier"), async () =>
        {
            var answer =
                await directory.ShowChildAsync<string, string>(Pick("Северная студия", "Northern Studio"), Create);
            if (answer is OverlayResult<string>.Completed added)
            {
                if (!choices.Items.Contains(added.Value))
                {
                    choices.Items.Add(added.Value);
                }

                choices.SelectedItem = added.Value;
                choices.ScrollIntoView(added.Value);
            }
        }, false), accept, ActionButton(Pick("Назад", "Back"), directory.Cancel));
    }

    private static Control Create(OverlayContext<string, string> editor)
    {
        var name = new TextBox { Text = editor.Input };
        var add = ActionButton(Pick("Добавить", "Add"), () => editor.Complete(name.Text!.Trim()), true);
        name.TextChanged += (_, _) => add.IsEnabled = !string.IsNullOrWhiteSpace(name.Text);
        return Panel(Pick("Новый поставщик", "New supplier"), name, add,
            ActionButton(Pick("Назад", "Back"), editor.Cancel));
    }
}
