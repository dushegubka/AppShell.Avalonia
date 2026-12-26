namespace AppShell.Avalonia.SampleApp.Examples.FlowLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.Navigation.Lifetimes;

internal sealed partial class FlowLab
{
    private ContentPage Catalog(bool filtered = false)
    {
        var filter = new TextBox
        {
            Text = filtered ? Pick("Рюкзаки · от 20 л", "Backpacks · 20 L or more") : Pick("Все товары", "All products")
        };
        var compare = ActionButton(Pick("Сравнить", "Compare"), Compare);
        if (filtered)
        {
            return Screen(Pick("Каталог · 2", "Catalog · 2"),
                Pick("Измените фильтр перед сравнением. После завершения он сохранится.",
                    "Edit the filter before comparing. Finish to see the same filter."), filter, compare);
        }

        return Screen(Pick("Каталог · 1", "Catalog · 1"),
            Pick("Начните сравнение здесь или откройте второй экземпляр каталога.",
                "Compare here or open another instance of this catalog."), filter,
            ActionButton(Pick("Открыть второй каталог", "Open second catalog"), () => Push(Catalog(true))),
            compare);
    }

    private async Task Compare()
    {
        if (await Nav.GetCurrentPageScopeAsync() is not { } origin)
        {
            _status.Text = Pick("Страница уже закрыта", "Page already closed");
            return;
        }

        await Push(Screen(Pick("Сравнение", "Comparison"),
            Pick("Рюкзак · 20 л или 35 л", "Backpack · 20 L or 35 L"),
            ActionButton(Pick("Подробнее", "Details"), () => Push(Details(origin)))));
    }

    private ContentPage Details(ShellPageScope origin) => Screen(Pick("Походный рюкзак", "Hiking backpack"),
        Pick("«Назад» вернёт к сравнению. Завершите выбор, чтобы сразу вернуться к источнику.",
            "Back returns to the comparison. Finish to go straight to your starting page."),
        ActionButton(Pick("Завершить", "Finish"), async () =>
        {
            var result = await Nav.PopToAsync(origin);
            _status.Text = result == NavigationResult.Completed
                ? Pick("Возврат к исходному экземпляру", "Returned to the original page instance")
                : Pick("Исходная страница недоступна", "Original page unavailable");
        }));

    private ContentPage Records(bool byAccount)
    {
        var serial = 0;
        var category = byAccount ? Pick("Компания", "Company") : Pick("Склад", "Warehouse");
        var number = byAccount ? 17 : 42;
        var title = byAccount ? Pick("Документы", "Documents") : Pick("Товары", "Products");

        Task<NavigationResult> Open(string owner)
        {
            var options = PageOptions.ReuseExisting((byAccount, owner, number));
            return Nav.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(Card(owner))))
                { Options = options });
        }

        ContentPage Card(string owner)
        {
            var instance = ++serial;
            var note = new TextBox
            {
                PlaceholderText =
                    byAccount ? Pick("Пометка к документу", "Document note") : Pick("Количество", "Quantity")
            };
            return Screen($"{category} {owner} · № {number}",
                Pick($"Экземпляр {instance}. Заполните поле перед переходом.",
                    $"Instance {instance}. Fill out the field before leaving."),
                note,
                ActionButton(Pick("Открыть журнал", "Open log"), () => Push(Screen(Pick("Журнал", "Log"),
                    Pick($"Последняя запись · {owner}/{number}", $"Latest entry · {owner}/{number}"),
                    ActionButton($"{category} A", () => Open("A")),
                    ActionButton($"{category} B", () => Open("B"), false)))),
                ActionButton($"{category} {(owner == "A" ? "B" : "A")}", () => Open(owner == "A" ? "B" : "A"), false));
        }

        return Screen(title,
            Pick("У карточек один номер и разные владельцы. Откройте A, затем B и снова A.",
                "These records share a number and have different owners. Open A, then B, then A again."),
            ActionButton($"{category} A · № {number}", () => Open("A")),
            ActionButton($"{category} B · № {number}", () => Open("B"), false));
    }
}
