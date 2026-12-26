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
    private ContentPage Basket() => Screen(Pick("Корзина", "Basket"), Pick(
            "Оформите заказ до конца. После оплаты проверьте число страниц и кнопку «Назад».",
            "Continue through delivery and payment. Once you pay, check the page count and the Back button."),
        ActionButton(Pick("К доставке", "Delivery"), () => Push(Screen(
            Pick("Доставка", "Delivery"), Pick("Самовывоз · сегодня", "Store pickup · today"),
            ActionButton(Pick("К оплате", "Payment"), () => Push(Screen(
                Pick("Оплата", "Payment"), Pick("Учебный заказ · 3 200 ₽", "Sample order · ₽3,200"),
                ActionButton(Pick("Оплатить", "Pay"), () => Restart(Receipt())))))))));

    private ContentPage Receipt() => Screen(Pick("Чек № 174", "Receipt #174"),
        Pick("Оплачено 3 200 ₽. В истории остался только чек.", "Paid ₽3,200. Only the receipt remains in history."),
        ActionButton(Pick("Новый заказ", "New order"), () => Restart(Basket())));

    private ContentPage Registration() => Screen(Pick("Регистрация", "Registration"),
        Pick(
            "Заполните анкету, вернитесь к имени и исправьте его. Затем начните новую анкету и проверьте, что форма пуста.",
            "Enter a name and address. Go back to edit the name, then start another signup and check that the form is blank."),
        ActionButton(Pick("Начать", "Start"), StartSignup));

    private Task<NavigationResult> StartSignup()
    {
        var options = new PageOptions { Group = new ShellPageGroup() };
        var name = new TextBox { PlaceholderText = Pick("Имя", "First name") };
        string? savedAddress = null;
        var step = Screen(Pick("Как вас зовут?", "Your name"),
            Pick("Исправить имя можно после возврата.", "Go back from the next step to edit your name."), name,
            ActionButton(Pick("Указать адрес", "Enter address"), () =>
            {
                if (string.IsNullOrWhiteSpace(name.Text))
                {
                    _status.Text = Pick("Введите имя", "Enter a name");
                    return Task.CompletedTask;
                }

                var address = new TextBox { PlaceholderText = Pick("Адрес", "Address"), Text = savedAddress };
                address.TextChanged += (_, _) => savedAddress = address.Text;
                return Push(Screen(Pick("Адрес", "Address"),
                    Pick(
                        $"Участник · {name.Text}\nВведите адрес. Нажмите «Назад», чтобы изменить имя и проверить сохранение адреса.",
                        $"Participant · {name.Text}\nEnter an address. Go back to edit the name and check that the address is retained."),
                    address,
                    ActionButton(Pick("Ещё одна анкета", "Start another signup"), StartSignup)), options);
            }));
        return Push(step, options);
    }

    private ContentPage Ticket() => Screen(Pick("Заказ билета", "Book a ticket"),
        Pick(
            "Выберите электронный билет и вернитесь с проверки заказа. Затем повторите с бумажным билетом и сравните, куда ведёт возврат.",
            "Choose Digital and go back from review. Try Paper next and compare where Back takes you."),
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
                Pick(
                    "Подтвердите адрес, введите учебный код и имитируйте перезапуск. Сравните, какие поля сохранились.",
                    "Confirm your address, enter a test code, then simulate a restart. Check which fields keep their values."),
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
