namespace AppShell.Avalonia.SampleApp.Examples.RegionLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static RegionLabsFactory;

internal static class Invoices
{
    internal static Control Create(AppShellSession session)
    {
        var reader = new NavigationRegion();
        var list = new ListBox { ItemsSource = new[] { "A", "B", "C" } };
        string?[] memos = [Pick("Оплата", "Payment"), Pick("Услуги", "Services"), Pick("Доставка", "Delivery")];
        var status = Note(Pick("В счёте A есть несохранённый аванс.", "Invoice A has an unsaved deposit."));
        var host = Host(reader);
        var current = -1;
        var changing = false;
        list.SelectionChanged += async (_, _) =>
        {
            var next = list.SelectedIndex;
            if (changing || next < 0 || current == next) return;
            changing = true;
            list.IsEnabled = false;
            try
            {
                var id = list.SelectedItem?.ToString();
                var saved = memos[next];
                var memo = new TextBox { Text = current < 0 ? Pick("Аванс", "Deposit") : saved };
                var save = ActionButton(Pick("Сохранить", "Save"), () =>
                {
                    memos[next] = saved = memo.Text;
                    status.Text = Pick($"Счёт {id} сохранён.", $"Invoice {id} saved.");
                    return Task.CompletedTask;
                }, true);
                var page = Page(Stack(Heading(Pick($"Счёт {id}", $"Invoice {id}")), Note(Pick("Назначение", "Memo")),
                    memo, save));
                var request = new ShellPageContent(page, CanLeaveAsync: async token =>
                    memo.Text == saved || await session.Dialogs.ConfirmAsync(
                        Pick($"Отбросить правки в счёте {id}?", $"Discard edits to invoice {id}?"), token));
                var result = await reader.ReplaceStackAsync(new ShellPageRequest(request));
                if (result == NavigationResult.Completed)
                {
                    if (current >= 0) status.Text = Pick($"Список и редактор · {id}", $"List and editor · {id}");
                    current = next;
                }
                else
                {
                    status.Text = Pick("Выделение восстановлено. Правки остались в редакторе.",
                        "Selection restored. Your edits are still in the editor.");
                }
            }
            finally
            {
                list.SelectedIndex = current;
                list.IsEnabled = true;
                changing = false;
            }
        };
        host.Loaded += (_, _) =>
        {
            if (current < 0) list.SelectedIndex = 0;
        };
        return Layout(Note(Pick(
                "Выберите B. Отмените переход, чтобы сохранить правки в A, затем повторите выбор и подтвердите его.",
                "Select B. Cancel to keep your draft in A, then select B again and confirm.")),
            Columns(list, host, "68,*"),
            status);
    }
}
