namespace AppShell.Avalonia.SampleApp.Examples.FlowLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Regions;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed partial class FlowLab
{
    private ContentPage Basket() => Screen(Pick("Корзина", "Basket"), Pick("Рюкзак · 3 200 ₽", "Backpack · ₽3,200"),
        ActionButton(Pick("К доставке", "Delivery"), () => Push(Screen(
            Pick("Доставка", "Delivery"), Pick("Самовывоз · сегодня", "Store pickup · today"),
            ActionButton(Pick("К оплате", "Payment"), () => Push(Screen(
                Pick("Оплата", "Payment"), Pick("Учебный заказ · 3 200 ₽", "Sample order · ₽3,200"),
                ActionButton(Pick("Оплатить", "Pay"), () => Restart(Receipt())))))))));

    private ContentPage Receipt() => Screen(Pick("Чек № 174", "Receipt #174"),
        Pick("Оплачено 3 200 ₽. В истории остался только чек.", "Paid ₽3,200. Only the receipt remains in history."),
        ActionButton(Pick("Новый заказ", "New order"), () => Restart(Basket())));

    private ContentPage Registration() => Screen(Pick("Регистрация", "Registration"),
        Pick("Каждая анкета получает собственную группу страниц.", "Each registration has its own page group."),
        ActionButton(Pick("Начать", "Start"), StartSignup));

    private Task<NavigationResult> StartSignup()
    {
        var options = new PageOptions { Group = new ShellPageGroup() };
        var name = new TextBox { PlaceholderText = Pick("Имя", "First name") };
        var address = new TextBox { PlaceholderText = Pick("Адрес", "Address") };
        var step = Screen(Pick("Как вас зовут?", "Your name"),
            Pick("Исправить имя можно после возврата.", "Go back from the next step to edit your name."), name,
            ActionButton(Pick("Указать адрес", "Enter address"), () =>
            {
                if (string.IsNullOrWhiteSpace(name.Text))
                {
                    _status.Text = Pick("Введите имя", "Enter a name");
                    return Task.CompletedTask;
                }

                return Push(Screen(Pick("Адрес", "Address"),
                    Pick($"Участник · {name.Text}", $"Participant · {name.Text}"), address,
                    ActionButton(Pick("Ещё одна анкета", "Start another signup"), StartSignup)), options);
            }));
        return Push(step, options);
    }

    private ContentPage Ticket() => Screen(Pick("Заказ билета", "Book a ticket"),
        Pick("Выберите формат и проверьте историю при возврате.", "Choose a format and inspect the history on Back."),
        ActionButton(Pick("Электронный", "Digital"), () => Push(Review(true))),
        ActionButton(Pick("Бумажный", "Paper"), () => Push(Screen(
            Pick("Доставка", "Delivery"), Pick("Курьер доставит билет завтра.", "Courier delivery tomorrow."),
            ActionButton(Pick("Проверить заказ", "Review order"), () => Push(Review(false))))), false));

    private ContentPage Review(bool digital) => Screen(Pick("Проверка заказа", "Review order"),
        digital
            ? Pick("Электронный билет · доставка пропущена", "Digital ticket · delivery skipped")
            : Pick("Бумажный билет · курьерская доставка", "Paper ticket · courier delivery"),
        ActionButton(Pick("Изменить выбор", "Edit selection"), () => Nav.GoBackAsync()));

    private ContentPage Address()
    {
        var wizard = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        Shell.SetRegion(host, wizard);
        NavigationPage.SetHasNavigationBar(host, false);
        string? confirmedAddress = null;

        Task<NavigationResult> Resume()
        {
            var next = confirmedAddress is null ? Shipping() : Payment(confirmedAddress);
            return wizard.ReplaceStackAsync(new ShellPageRequest(next));
        }

        ContentPage Shipping()
        {
            var address = new TextBox { Text = Pick("Лесная, 12", "12 Forest Street") };
            return Screen(Pick("Адрес доставки", "Shipping address"),
                Pick("В памяти примера сохранится только подтверждённый адрес.",
                    "Only the confirmed address will be kept in the demo's memory."),
                address, ActionButton(Pick("Подтвердить", "Confirm"), () =>
                {
                    if (string.IsNullOrWhiteSpace(address.Text))
                    {
                        _status.Text = Pick("Заполните адрес", "Enter an address");
                        return Task.CompletedTask;
                    }

                    confirmedAddress = address.Text.Trim();
                    return Resume();
                }));
        }

        ContentPage Payment(string address) => Screen(Pick("Оплата", "Payment"),
            Pick($"Адрес · {address}", $"Address · {address}"),
            new TextBox { PlaceholderText = Pick("Учебный код", "Test code") },
            ActionButton(Pick("Имитировать перезапуск", "Simulate restart"), async () =>
            {
                if (await Resume() == NavigationResult.Completed)
                {
                    _status.Text = Pick("Восстановлен адрес. Форма оплаты пустая.",
                        "Address restored. The payment form is blank.");
                }
            }),
            ActionButton(Pick("Начать заново", "Start over"), () =>
            {
                confirmedAddress = null;
                return Resume();
            }, false));

        host.Content = Shipping();
        var root = new ContentPage { Content = new Grid { Children = { host } } };
        NavigationPage.SetHasNavigationBar(root, false);
        Shell.SetIsNavigationVisible(root, false);
        return root;
    }
}
