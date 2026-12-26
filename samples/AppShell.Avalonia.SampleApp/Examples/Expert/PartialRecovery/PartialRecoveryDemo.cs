namespace AppShell.Avalonia.SampleApp.Examples.Expert.PartialRecovery;

using System.Text.Json;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.State;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class PartialRecoveryDemo : UserControl, IAsyncDisposable
{
    private readonly WorkspaceCodec _codec = new();
    private readonly TextBlock _status = Label(string.Empty);
    private readonly Border _workspace = new() { MinHeight = 308 };
    private readonly WrapPanel _choices = new() { ItemSpacing = 6, LineSpacing = 6, IsVisible = false };
    private readonly Grid _layout = new() { RowDefinitions = new RowDefinitions("Auto,Auto,*"), RowSpacing = 8 };
    private AppShellSession? _session;
    private byte[]? _saved;
    private bool _executing;
    private bool _disposed;

    internal PartialRecoveryDemo()
    {
        _choices.Children.Add(Action(Pick("Восстановить всё", "Restore all"), () => RestoreAsync(RecoveryMode.Complete),
            true));
        _choices.Children.Add(Action(Pick("Без области", "No region"), () => RestoreAsync(RecoveryMode.NoRegion)));
        _choices.Children.Add(
            Action(Pick("Страница удалена", "Page removed"), () => RestoreAsync(RecoveryMode.Removed)));
        _choices.Children.Add(Action(Pick("Версия 2", "Version 2"), () => RestoreAsync(RecoveryMode.NewVersion)));
        _choices.Children.Add(Action(Pick("Сначала", "Start over"), StartOverAsync));
        Grid.SetRow(_status, 1);
        Grid.SetRow(_workspace, 2);
        _layout.Children.Add(_choices);
        _layout.Children.Add(_status);
        _layout.Children.Add(_workspace);
        Content = new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Light,
            Child = new ScrollViewer
            {
                Background = Brushes.White,
                Content = new Border { Padding = new Thickness(12), Child = _layout }
            }
        };
        StartWorkspace(RecoveryMode.Complete);
    }

    private AppShellSession StartWorkspace(RecoveryMode mode)
    {
        var session = new AppShellSession();
        _session = session;
        var invoice = ShellPageTarget<string>.Create(
                static (_, context) => context.Input, InvoicePage)
            .WithRestoration("invoice", mode == RecoveryMode.NewVersion ? 2 : 1);
        var order = ShellPageTarget.Create<OrderDraft>(static _ => new OrderDraft(),
                draft => OrderPage(draft, mode == RecoveryMode.NoRegion ? null : invoice))
            .WithRestoration<string>("order");
        session.RegisterForRestore(order);
        if (mode != RecoveryMode.Removed)
        {
            session.RegisterForRestore(invoice);
        }

        var home = Panel(Heading(Pick("Рабочее пространство", "Workspace")));
        if (_saved is null)
        {
            _status.Text = Pick("Откройте заказ, измените заметку и откройте счёт.",
                "Open an order, edit the note and open the invoice.");
            home.Children.Add(Label(Pick("Заказ №408 · счёт открывается внутри карточки заказа.",
                "Order #408 · the invoice opens inside the order.")));
            home.Children.Add(Action(Pick("Открыть заказ", "Open order"), async () =>
            {
                var result = await session.Navigation.PushAsync(order);
                _status.Text = result == NavigationResult.Completed
                    ? Pick("Измените заметку и откройте счёт в области details.",
                        "Edit the note and open the invoice in the details region.")
                    : result.ToString();
            }, true));
            home.Children.Add(Label(Pick(
                "Сохраните обе страницы и проверьте, какие данные вернутся при изменении приложения.",
                "Save both pages and check what survives an application update.")));
        }
        else
        {
            home.Children.Add(Label(Pick("Открыта начальная страница. Восстановите всё, чтобы вернуться к заказу.",
                "Home is open. Choose Restore all to return to the order.")));
        }

        var section = new ShellSection
        {
            Id = "orders",
            Header = Pick("Заказы", "Orders"),
            Content = new ContentPage { Content = home },
            PageTransition = null
        };
        NavigationPage.SetHasNavigationBar(section, false);
        Shell.SetIsNavigationVisible(section, false);
        _workspace.Child = new Shell
        {
            Session = session,
            PageTransition = null,
            HandleSystemBack = false,
            IsAdaptive = false,
            Items = { section },
            SelectedIndex = 0
        };
        return session;
    }

    private ContentPage OrderPage(OrderDraft draft, ShellPageTarget<string>? invoice)
    {
        var editor = new TextBox { Text = draft.Note };
        editor.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty)
            {
                draft.Note = editor.Text ?? string.Empty;
            }
        };
        draft.Restored += text => editor.Text = text;
        var content = Panel(Heading(Pick("Заказ №408", "Order #408")), Label(Pick("Заметка", "Note")), editor);
        if (invoice is not null)
        {
            var details = new NavigationRegion { RestorationKey = "details" };
            var host = new NavigationPage { PageTransition = null, Height = 125 };
            Shell.SetRegion(host, details);
            NavigationPage.SetHasNavigationBar(host, false);
            var open = Action(Pick("Открыть счёт", "Open invoice"), async () =>
            {
                var result = await details.PushAsync(invoice, "408");
                _status.Text = result == NavigationResult.Completed
                    ? Pick("Сохраните снимок. Демо закроет только эту сессию.",
                        "Save a snapshot. Only this demo session will close.")
                    : result.ToString();
            }, true);
            details.Changed += (_, state) => open.IsVisible = state.CurrentPageId is null;
            content.Children.Add(open);
            content.Children.Add(host);
        }

        return new ContentPage { Content = new ScrollViewer { Content = content } };
    }

    private ContentPage InvoicePage(string number)
    {
        var invoice = Panel(Heading(Pick($"Счёт №{number}", $"Invoice #{number}")));
        if (_saved is null)
        {
            invoice.Children.Add(Action(Pick("Сохранить и прервать", "Save and interrupt"), CaptureAsync, true));
        }
        else
        {
            invoice.Children.Add(Label(Pick("Счёт открыт в области details.", "The invoice is open in details.")));
        }

        return new ContentPage { Content = invoice };
    }

    private async Task CaptureAsync()
    {
        if (_session is not { } session)
        {
            return;
        }

        var state = await session.CaptureAsync(_codec);
        _saved = JsonSerializer.SerializeToUtf8Bytes(state, WorkspaceJson.Default.Snapshot);
        await CloseAsync();
        if (_disposed)
        {
            return;
        }

        _choices.IsVisible = true;
        _status.Text = Pick($"Сессия закрыта. Снимок в памяти: {_saved.Length} байт.",
            $"Session closed. In-memory snapshot: {_saved.Length} bytes.");
        _workspace.Child = Panel(Heading(Pick("Выберите способ запуска", "Choose a startup mode")),
            Label(Pick(
                "Без области — вернётся только заказ. Удалённая страница и версия 2 проверяют совместимость до открытия страниц.",
                "No region recovers only the order. The removed page and version 2 check compatibility before opening any pages.")),
            Label(Pick("Каждая кнопка запускает новую сессию с тем же снимком.",
                "Each button starts a fresh session with the same snapshot.")));
    }

    private async Task RestoreAsync(RecoveryMode mode)
    {
        if (_saved is null)
        {
            return;
        }

        await CloseAsync();
        if (_disposed)
        {
            return;
        }

        var session = StartWorkspace(mode);
        _layout.UpdateLayout();
        var state = JsonSerializer.Deserialize(_saved, WorkspaceJson.Default.Snapshot)!;
        var result = await session.RestoreAsync(state, _codec);
        _status.Text = Report(result);
    }

    private static string Report(RestoreResult result)
    {
        if (result.IsPartial)
        {
            return Pick(
                $"Частично восстановлено · {result.Status} · {result.FailedRegion}. Заказ сохранён. Нажмите «Восстановить всё».",
                $"Partial restore · {result.Status} · {result.FailedRegion}. Order retained. Choose Restore all.");
        }

        if (result.Status == NavigationResult.Completed)
        {
            return Pick("Готово · заказ и счёт восстановлены.", "Completed · Order and invoice recovered.");
        }

        if (result.Status != NavigationResult.UnknownPage)
        {
            return Pick($"Восстановление остановлено · {result.Status} · {result.FailedSection}",
                $"Recovery stopped · {result.Status} · {result.FailedSection}");
        }

        var reason = result.VersionMismatch
            ? Pick("Версии не совпали · v1 → v2", "Version mismatch · v1 → v2")
            : Pick("Страница отсутствует", "Page missing");
        return $"{reason} · {result.Status} · {result.FailedKey}";
    }

    private async Task StartOverAsync()
    {
        await CloseAsync();
        if (_disposed)
        {
            return;
        }

        _saved = null;
        _choices.IsVisible = false;
        StartWorkspace(RecoveryMode.Complete);
    }

    private async ValueTask CloseAsync()
    {
        _workspace.Child = null;
        if (_session is { } previous)
        {
            _session = null;
            await previous.DisposeAsync();
        }
    }

    public ValueTask DisposeAsync()
    {
        _disposed = true;
        return CloseAsync();
    }

    private Button Action(string caption, Func<Task> command, bool primary = false)
    {
        var action = new Button { Content = caption };
        action.Classes.Set("primary", primary);
        action.Click += async (_, _) =>
        {
            if (_executing || _disposed)
            {
                return;
            }

            _executing = true;
            _choices.IsEnabled = false;
            action.IsEnabled = false;
            try
            {
                await command();
            }
            catch (Exception error)
            {
                _status.Text = Pick($"Проверка прервана: {error.Message}", $"Check stopped: {error.Message}");
            }
            finally
            {
                _choices.IsEnabled = true;
                action.IsEnabled = true;
                _executing = false;
            }
        };
        return action;
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#495374")
    };

    private static TextBlock Heading(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        FontWeight = FontWeight.SemiBold,
        FontSize = 19,
        Foreground = Brush.Parse("#252950")
    };

    private static StackPanel Panel(params Control[] controls)
    {
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(10) };
        foreach (var control in controls)
        {
            panel.Children.Add(control);
        }

        return panel;
    }
}
