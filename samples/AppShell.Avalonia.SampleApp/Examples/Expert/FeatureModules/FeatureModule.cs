namespace AppShell.Avalonia.SampleApp.Examples.Expert.FeatureModules;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;
using static FeatureUi;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class FeatureModule : IAsyncDisposable
{
    private readonly NavigationRegion _region = new();

    private FeatureModule(string id, string name, string preview, string action, ShellPageTarget target)
    {
        var open = ActionButton(action, async () => await _region.PushAsync(target), true);
        var host = new NavigationPage
        {
            PageTransition = null,
            Content = Page(Text(name, true), Text(preview), open)
        };
        NavigationPage.SetHasNavigationBar(host, false);
        Shell.SetRegion(host, _region);

        var root = new ContentPage { Content = new Grid { Children = { host } }, Background = Brushes.White };
        Shell.SetIsNavigationVisible(root, false);
        NavigationPage.SetHasNavigationBar(root, false);
        Section = new ShellSection { Id = id, Header = name, Content = root, PageTransition = null };
        Shell.SetIsNavigationVisible(Section, false);
        NavigationPage.SetHasNavigationBar(Section, false);
    }

    internal ShellSection Section { get; }

    internal static FeatureModule CreateOrders()
    {
        var target = ShellPageTarget.Create(nav => new OrderSummary(nav), order =>
        {
            var page = Page(
                Text(Pick($"Заказ № {order.Number}", $"Order #{order.Number}"), true),
                Text(Pick($"Настольная лампа · {order.Lamps} шт.", $"Desk lamp · {order.Lamps} units")),
                Text(Pick("Для сборки заказа проверьте остаток в разделе «Склад».",
                    "Check Stock for enough lamps to fill the order.")),
                ActionButton(Pick("К заказам", "Back to orders"), async () => await order.Navigator.GoBackAsync()));
            page.DataContext = order;
            return page;
        });
        return new FeatureModule("orders", Pick("Заказы", "Orders"),
            Pick("Сегодня к сборке · 1 заказ", "Ready to pack today · 1 order"),
            Pick("Открыть заказ", "Open order"), target);
    }

    internal static FeatureModule CreateStock()
    {
        // Scope the item to this installation. Back releases its page, unload releases the model.
        StockItem? item = null;
        var target = ShellPageTarget.Create(nav => item ??= new StockItem(nav), StockPage);
        return new FeatureModule("stock", Pick("Склад", "Stock"),
            Pick("Освещение · 1 товар", "Lighting · 1 item"), Pick("Открыть товар", "Open item"), target);
    }

    private static ContentPage StockPage(StockItem item)
    {
        string Balance() => Pick($"В наличии: {item.Quantity}", $"On hand: {item.Quantity}");
        var value = Text(Balance());
        value.Foreground = Violet;
        var receive = ActionButton(Pick("Принять 5 шт.", "Receive 5"), () =>
        {
            item.Receive(5);
            value.Text = Balance();
        }, true);
        var page = Page(Text(Pick("Настольная лампа", "Desk lamp"), true), value, receive,
            ActionButton(Pick("К складу", "Back to stock"), async () => await item.Navigator.GoBackAsync()));
        page.DataContext = item;
        return page;
    }

    public ValueTask DisposeAsync() => _region.DisposeAsync();
}
