namespace AppShell.Avalonia.SampleApp.Examples.Expert.FormCascade;

using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class FormCascadeDemo : UserControl, IAsyncDisposable
{
    private readonly AppShellSession _session = new();
    private readonly PopupAnchorId _recipientAnchor = new("order-recipient");

    internal FormCascadeDemo()
    {
        var heading = Pick("Заказ № 204", "Order #204");
        var page = new ContentPage { Content = OrderPage(heading) };
        NavigationPage.SetHasNavigationBar(page, false);
        Shell.SetIsNavigationVisible(page, false);
        var section = new ShellSection { Id = "dispatch", Header = heading, Content = page };
        NavigationPage.SetHasNavigationBar(section, false);
        Shell.SetIsNavigationVisible(section, false);
        var shell = new Shell
        {
            Session = _session,
            IsAdaptive = false,
            HandleSystemBack = false,
            Items = { section },
            SelectedIndex = 0
        };
        var host = new AppShellOverlayHost
        {
            Session = _session,
            Content = shell,
            ApplySafeAreaPadding = false,
            MaxBottomSheetWidth = 390,
            BottomSheetHorizontalAlignment = HorizontalAlignment.Center
        };
        host.Resources["AppShell.Overlay.DismissLabel"] = Pick("Закрыть", "Dismiss");
        host.Resources["AppShell.Overlay.DialogLabel"] = Pick("Диалог", "Dialog");
        host.Resources["AppShell.Overlay.BottomSheetLabel"] = Pick("Нижняя панель", "Bottom sheet");
        Content = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = host };
        ClipToBounds = true;
    }

    public ValueTask DisposeAsync() => _session.DisposeAsync();

    private Control OrderPage(string title)
    {
        var savedName = Pick("Анна", "Anna");
        var recipient = Label(Pick($"Получатель · {savedName}", $"Recipient · {savedName}"));
        AppShellOverlayHost.SetPopupAnchor(recipient, _recipientAnchor);
        var status = Label(Pick(
            "Измените имя в карточке получателя. На обратном пути подтверждайте каждый шаг или отмените любой из них.",
            "Edit the name in the recipient card. On the way back, confirm each step or cancel any one of them."));
        return Form(title, recipient, status, Open(Pick("Оформить доставку", "Prepare delivery"), async () =>
        {
            var result = await _session.Modals.ShowAsync<string, string>(savedName, Order, ModalPresentation.Dialog);
            if (result is OverlayResult<string>.Completed order)
            {
                savedName = order.Value;
                recipient.Text = Pick($"Получатель · {savedName}", $"Recipient · {savedName}");
                status.Text = Pick("Заказ оформлен. Откройте его снова и проверьте имя.",
                    "Order placed. Reopen it to check the name.");
            }
            else
            {
                status.Text = Pick("Оформление отменено. В заказе осталось прежнее имя.",
                    "Checkout cancelled. The original name was kept.");
            }
        }));
    }

    private Control Order(OverlayContext<string, string> order) =>
        Step(order, Pick("1 / 4   Заказ", "1 / 4   Order"), Pick("Черновик", "Order draft"),
            Pick("Способ получения", "Delivery method"), Delivery, ModalPresentation.BottomSheet,
            Pick("Оформить заказ", "Place order"));

    private Control Delivery(OverlayContext<string, string> sheet)
    {
        var placement = new ModalPresentation.AnchoredAdaptive(_recipientAnchor, 240, ModalPlacement.Dialog,
            FallbackOnAnchorLoss: true);
        return Step(sheet, Pick("2 / 4   Доставка", "2 / 4   Delivery"), Pick("Курьер", "Courier"),
            Pick("Карточка получателя", "Recipient card"), Recipient, placement,
            Pick("Подтвердить доставку", "Confirm delivery"));
    }

    private static Control Recipient(OverlayContext<string, string> popup)
    {
        var card = Step(popup, Pick("3 / 4   Получатель", "3 / 4   Recipient"), Pick("Карточка", "Card"),
            Pick("Изменить имя", "Edit name"), EditName, ModalPresentation.Dialog,
            Pick("Подтвердить получателя", "Confirm recipient"));
        card.MaxWidth = 260;
        return card;
    }

    private static Control Step(OverlayContext<string, string> parent, string title, string field, string next,
        Func<OverlayContext<string, string>, object> child, ModalPresentation placement, string confirm)
    {
        var draft = parent.Input;
        var name = Label($"{field} · {draft}");
        var open = Open(next, async () =>
        {
            var result = await parent.ShowChildAsync<string, string>(draft, child, placement);
            if (result is OverlayResult<string>.Completed selected)
            {
                draft = selected.Value;
                name.Text = $"{field} · {draft}";
            }
        });
        return Form(title, name, open, Apply(confirm, () => parent.Complete(draft)), Cancel(parent.Cancel));
    }

    private static Control EditName(OverlayContext<string, string> editor)
    {
        var field = new TextBox { Text = editor.Input, MaxLength = 36, PlaceholderText = Pick("Имя", "Name") };
        var apply = Apply(Pick("Применить имя", "Apply name"), () => editor.Complete(field.Text!.Trim()));
        field.TextChanged += (_, _) => apply.IsEnabled = !string.IsNullOrWhiteSpace(field.Text);
        return Form(Pick("4 / 4   Имя получателя", "4 / 4   Recipient name"), field,
            Label(Pick("Подтвердите имя на каждом уровне, чтобы изменить заказ.",
                "Confirm at each level to update the order.")), apply, Cancel(editor.Cancel));
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#414D6C")
    };

    private static Control Form(string title, params Control[] children)
    {
        var heading = Label(title);
        heading.FontSize = 19;
        heading.FontWeight = FontWeight.SemiBold;
        heading.Foreground = Brush.Parse("#272B67");
        var panel = new StackPanel { Spacing = 9, Children = { heading } };
        foreach (var child in children)
        {
            panel.Children.Add(child);
        }

        return new Border
        {
            MaxWidth = 360,
            Padding = new Thickness(12),
            Background = Brushes.White,
            CornerRadius = new CornerRadius(10),
            VerticalAlignment = VerticalAlignment.Center,
            Child = panel
        };
    }

    private static Button Button(string caption) => new()
    {
        Content = new TextBlock { Text = caption, TextWrapping = TextWrapping.Wrap },
        HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center
    };

    private static Button Cancel(Action cancel)
    {
        var button = Button(Pick("Отмена", "Cancel"));
        button.Click += (_, _) => cancel();
        return button;
    }

    private static Button Apply(string caption, Action complete)
    {
        var button = Button(caption);
        button.Classes.Add("primary");
        button.Click += (_, _) => complete();
        return button;
    }

    private static Button Open(string caption, Func<Task> show)
    {
        var button = Button(caption);
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try
            {
                await show();
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }
}
