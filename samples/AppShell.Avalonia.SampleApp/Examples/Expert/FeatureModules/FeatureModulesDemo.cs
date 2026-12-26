namespace AppShell.Avalonia.SampleApp.Examples.Expert.FeatureModules;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using static FeatureUi;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class FeatureModulesDemo : UserControl, IAsyncDisposable
{
    private readonly AppShellSession _session = new();
    private readonly FeatureModule _orders = FeatureModule.CreateOrders();
    private readonly Shell _shell;
    private readonly TextBlock _status = Text(Pick("Склад отключён", "Stock offline"));
    private readonly Button _manage;
    private readonly Button _ordersTab;
    private readonly Button _stockTab;
    private readonly StackPanel _confirm;
    private FeatureModule? _stock;
    private bool _busy;
    private bool _disposed;

    internal FeatureModulesDemo()
    {
        _shell = new Shell
        {
            IsAdaptive = false,
            HandleSystemBack = false,
            Session = _session,
            Background = Brushes.White,
            Items = { _orders.Section },
            SelectedIndex = 0
        };

        _ordersTab = ActionButton(Pick("Заказы", "Orders"), () => SwitchTo("orders"));
        _stockTab = ActionButton(Pick("Склад", "Stock"), () => SwitchTo("stock"));
        var tabs = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 6 };
        _ordersTab.HorizontalAlignment = _stockTab.HorizontalAlignment = HorizontalAlignment.Stretch;
        Grid.SetColumn(_stockTab, 1);
        tabs.Children.Add(_ordersTab);
        tabs.Children.Add(_stockTab);

        _manage = ActionButton(Pick("Подключить склад", "Load stock"), Manage, true);
        _confirm = new StackPanel
        {
            Spacing = 8,
            IsVisible = false,
            Children =
            {
                Text(Pick("Отключить склад? Остаток и история склада будут сброшены.",
                    "Unload Stock? Its balance and navigation history will be reset.")),
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Children =
                    {
                        ActionButton(Pick("Отмена", "Cancel"), () => Confirm(false)),
                        ActionButton(Pick("Отключить", "Unload"), UnloadStock, true)
                    }
                }
            }
        };
        var moduleBar = new StackPanel
        {
            Margin = new Thickness(14),
            Spacing = 10,
            Children =
            {
                _status, _manage, _confirm, tabs
            }
        };
        var body = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        Grid.SetRow(_shell, 1);
        body.Children.Add(new Border { Background = Brush.Parse("#F7F8FD"), Child = moduleBar });
        body.Children.Add(_shell);
        Content = new Border
        {
            BorderThickness = new Thickness(1),
            BorderBrush = Line,
            Background = Brushes.White,
            CornerRadius = new CornerRadius(12),
            ClipToBounds = true,
            Child = body
        };
        MinHeight = 430;
        _shell.SelectionChanged += (_, _) => UpdateTabs();
        UpdateTabs();
    }

    private void UpdateTabs()
    {
        var stockActive = _shell.SelectedSection?.Id == "stock";
        _stockTab.IsVisible = _stock is not null;
        Grid.SetColumnSpan(_ordersTab, _stock is null ? 2 : 1);
        _stockTab.Background = stockActive ? Tint : Brushes.White;
        _ordersTab.Background = stockActive ? Brushes.White : Tint;
        _stockTab.Foreground = stockActive ? Violet : Brushes.Black;
        _ordersTab.Foreground = stockActive ? Brushes.Black : Violet;
        _manage.Content = _stock is null
            ? Pick("Подключить склад", "Load stock")
            : Pick("Отключить склад", "Unload stock");
    }

    private void Manage()
    {
        if (_stock is null)
            Run(LoadStock);
        else
            Confirm(true);
    }

    private void Confirm(bool show)
    {
        _confirm.IsVisible = show;
        _manage.IsVisible = !show;
        _shell.IsEnabled = !show;
        _ordersTab.IsEnabled = _stockTab.IsEnabled = !show;
    }

    private void SwitchTo(string id)
    {
        if (_shell.SelectedSection?.Id != id)
            Run(() => Select(id));
    }

    private async Task<bool> Select(string id)
    {
        var result = await _session.Navigation.SelectSectionAsync(new ShellSectionId(id));
        if (result == NavigationResult.Completed)
            return true;
        _status.Text = Pick("Раздел недоступен. Повторите выбор.", "Section unavailable. Try selecting it again.");
        return false;
    }

    private async Task LoadStock()
    {
        _stock = FeatureModule.CreateStock();
        _shell.Items.Add(_stock.Section);
        if (await Select("stock"))
            _status.Text = Pick("Подключено 2 модуля · у каждого своя история",
                "2 modules loaded · each has its own history");
        else
            await RemoveStock();
    }

    private void UnloadStock()
    {
        Confirm(false);
        Run(async () =>
        {
            if (_shell.SelectedSection != _orders.Section && !await Select("orders"))
                return;
            await RemoveStock();
            _status.Text = Pick("Склад отключён · заказы сохранены", "Stock unloaded · orders kept");
        });
    }

    private async Task RemoveStock()
    {
        if (_stock is not { } module)
            return;
        _shell.Items.Remove(module.Section);
        _stock = null;
        await module.DisposeAsync();
    }

    private async void Run(Func<Task> work)
    {
        if (_busy || _disposed)
            return;
        _busy = true;
        IsEnabled = false;
        try
        {
            await work();
        }
        catch (OperationCanceledException)
        {
            _status.Text = Pick("Действие отменено", "Action cancelled");
        }
        finally
        {
            _busy = false;
            UpdateTabs();
            IsEnabled = true;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;
        if (_stock is not null)
            await _stock.DisposeAsync();
        await _orders.DisposeAsync();
        await _session.DisposeAsync();
    }
}
