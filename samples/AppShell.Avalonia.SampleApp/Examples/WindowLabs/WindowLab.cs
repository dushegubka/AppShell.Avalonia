namespace AppShell.Avalonia.SampleApp.Examples.WindowLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Windows;
using Microsoft.Extensions.DependencyInjection;
using static LabPane;

internal sealed class WindowLab
{
    private static readonly TimeSpan ReportDuration = TimeSpan.FromSeconds(9);
    private readonly RecipeId _recipe;
    private readonly LabPane _first;
    private readonly PaneFocus? _focus;
    private readonly PaneFocus _activeStream = new();
    private readonly SharedEditor? _editor;
    private readonly Grid _panes = new() { ColumnDefinitions = new ColumnDefinitions("*,*") };
    private readonly Grid _switcher = new() { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };
    private readonly Button _showA;
    private readonly Button _showB;
    private readonly TextBlock _status = Label("");
    private readonly Button _open;
    private LabPane? _second;
    private DraftSet? _drafts;
    private Window? _window;
    private bool _showSecondary;
    private bool _leaving;
    private bool _approved;

    internal Grid View { get; } = new() { RowDefinitions = new RowDefinitions("Auto,Auto,*"), RowSpacing = 8 };

    internal WindowLab(RecipeId recipe)
    {
        _recipe = recipe;
        var desktop = OperatingSystem.IsWindows();
        _status.Text = desktop
            ? Pick("A в примере. B откроется в отдельном окне Windows.",
                "A is here. B opens in a separate Windows window.")
            : Pick("Две сессии AppShell в одном окне.", "Two AppShell sessions in one window.");
        _focus = desktop ? null : _activeStream;
        _first = new LabPane(new AppShellSession { DefaultToastDuration = TimeSpan.FromSeconds(4) }, Title(false));
        _panes.Children.Add(_first.View);
        _open = ActionButton(
            recipe == RecipeId.EditorHandoff
                ? Pick("Передать права B", "Transfer rights to B")
                : Pick("Открыть B", "Open B"), Open, true);
        _showA = ActionButton(Pick("Сессия A", "Session A"), () => Show(false));
        _showB = ActionButton(Pick("Сессия B", "Session B"), () => Show(true));
        Grid.SetColumn(_showB, 1);
        _switcher.Children.Add(_showA);
        _switcher.Children.Add(_showB);
        Grid.SetRow(_switcher, 1);
        Grid.SetRow(_panes, 2);
        View.Children.Add(_status);
        View.Children.Add(_switcher);
        View.Children.Add(_panes);
        _panes.SizeChanged += (_, _) => Layout();
        View.DetachedFromVisualTree += Exit;
        if (desktop && recipe == RecipeId.WindowFocus) View.AttachedToVisualTree += AttachMonitor;

        switch (recipe)
        {
            case RecipeId.EditorHandoff:
                _editor = new SharedEditor(_first.Body);
                break;
            case RecipeId.WindowDrafts:
                _first.Body.Children.Add(Guide(Pick(
                    "Сохраните один документ в B и закройте B. Для оставшихся двух документов появится один вопрос.",
                    "Save one draft in B, then close B. You should see a single prompt for both remaining drafts.")));
                _first.Body.Children.Add(Label(Pick(
                    "Отметьте «Правка во время подтверждения». Даже после согласия окно останется открытым, чтобы сохранить новую правку.",
                    "Select Edit during confirmation. Even if you confirm, B will stay open to protect the new change.")));
                break;
            default:
                Fill(_first, false);
                break;
        }

        _first.Actions.Children.Add(_open);
        Layout();
        if (_focus is not null) Open();
    }

    private void Layout()
    {
        var narrow = _panes.Bounds.Width < 584;
        var alongside = _focus is not null && !narrow && _second is not null;
        _switcher.IsVisible = _focus is not null && narrow && _second is not null;
        _showA.IsEnabled = _showSecondary;
        _showB.IsEnabled = !_showSecondary;
        _panes.ColumnDefinitions[1].Width = alongside ? GridLength.Star : new GridLength(0);
        _panes.ColumnSpacing = alongside ? 10 : 0;
        _first.View.IsVisible = alongside || !_showSecondary || _focus is null;
        if (_focus is not null && _second is { } second)
        {
            Grid.SetColumn(second.View, alongside ? 1 : 0);
            second.View.IsVisible = alongside || _showSecondary;
        }
    }

    private void Show(bool secondary)
    {
        _showSecondary = secondary;
        _focus?.Select(secondary);
        Layout();
    }

    private void Open()
    {
        if (_second is not null)
        {
            if (_editor is { IsPreview: true })
            {
                _editor.Transfer();
                _open.Content = Pick("Перейти в B", "Switch to B");
            }

            if (_window is { WindowState: WindowState.Minimized }) _window.WindowState = WindowState.Normal;
            _window?.Activate();
            Show(true);
            return;
        }

        _open.IsEnabled = false;
        if (_focus is null)
        {
            OpenWindow();
            return;
        }

        var session = new AppShellSession
        {
            DefaultToastDuration = _recipe == RecipeId.Reports ? ReportDuration : _first.Session.DefaultToastDuration,
            MaxPendingNavigations = _recipe == RecipeId.Reports ? 10 : _first.Session.MaxPendingNavigations
        };
        _second = CreateSecondary(session);
        _panes.Children.Add(_second.View);
        _open.IsEnabled = true;
        if (_editor is null) _open.Content = Pick("Перейти в B", "Switch to B");
        Show(_editor is null && _panes.Bounds.Width > 0 && _panes.Bounds.Width < 584);
    }

    private string Title(bool secondary) => (_recipe, secondary) switch
    {
        (RecipeId.Reports, true) => Pick("B  ·  Отчёты", "B  ·  Reports"),
        (RecipeId.Reports, false) => Pick("A  ·  Проекты", "A  ·  Projects"),
        (RecipeId.DocumentWindow, true) => Pick("B  ·  Договор", "B  ·  Contract"),
        (RecipeId.DocumentWindow, false) => Pick("A  ·  Смета", "A  ·  Estimate"),
        (RecipeId.WindowDrafts, true) => Pick("B  ·  Черновики", "B  ·  Drafts"),
        (RecipeId.WindowDrafts, false) => Pick("A  ·  Документы", "A  ·  Documents"),
        (RecipeId.WindowFocus, true) => Pick("B  ·  Датчик 2", "B  ·  Sensor 2"),
        (RecipeId.WindowFocus, false) => Pick("A  ·  Датчик 1", "A  ·  Sensor 1"),
        _ => secondary ? Pick("B  ·  Редактор", "B  ·  Editor") : Pick("A  ·  Редактор", "A  ·  Editor")
    };

    private void Fill(LabPane pane, bool secondary)
    {
        switch (_recipe)
        {
            case RecipeId.Reports:
                WindowExamples.Report(pane, secondary);
                break;
            case RecipeId.DocumentWindow:
                WindowExamples.Document(pane, secondary);
                break;
            case RecipeId.WindowFocus:
                WindowExamples.Monitor(pane, secondary, _activeStream, _focus is null);
                break;
            case RecipeId.WindowDrafts:
                _drafts = new DraftSet(pane);
                break;
            case RecipeId.EditorHandoff:
                _editor!.Attach(pane.Body);
                if (_focus is null) _editor.Transfer();
                break;
        }
    }

    private LabPane CreateSecondary(AppShellSession session)
    {
        var pane = new LabPane(session, Title(true));
        Prepare(pane);
        return pane;
    }

    private void Prepare(LabPane pane)
    {
        Fill(pane, true);
        pane.Actions.Children.Add(ActionButton(Pick("Закрыть B", "Close B"), Close));
        _status.Text = _focus is null
            ? Pick("B открыто в отдельном окне. Переключайтесь между окнами A и B.",
                "B is in a separate window. Switch between windows A and B.")
            : Pick("Две сессии AppShell в одном окне. Переключайтесь между A и B.",
                "Two AppShell sessions in one window. Switch between A and B.");
    }

    private async void OpenWindow()
    {
        string? failure = null;
        try
        {
            if (_recipe == RecipeId.Reports)
            {
                await using var provider = new ServiceCollection()
                    .AddAppShell(shell =>
                    {
                        shell.DefaultToastDuration = _first.Session.DefaultToastDuration;
                        shell.ForWindow<ReportsWindow>(options =>
                        {
                            options.MaxPendingNavigations = 10;
                            options.DefaultToastDuration = ReportDuration;
                        });
                    }).BuildServiceProvider();
                var report = await provider.OpenShellWindowAsync<ReportsWindow>();
                _window = report;
                _second = report.Pane;
                Prepare(_second);
                ConfigureWindow(report);
                await report.WhenShellWindowClosedAsync();
            }
            else
            {
                var windows = new ShellWindows<string>((title, session) =>
                {
                    _second = CreateSecondary(session);
                    _window = new Window { Title = title, Content = _second.View };
                    ConfigureWindow(_window);
                    return _window;
                });
                windows.Open(Title(true), out var closed);
                await closed;
            }
        }
        catch (Exception error)
        {
            failure = Pick($"Ошибка окна B · {error.Message}", $"Window B error · {error.Message}");
        }
        finally
        {
            Reset();
            if (failure is not null) _status.Text = failure;
        }
    }

    private void AttachMonitor(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (TopLevel.GetTopLevel(View) is Window window)
        {
            window.Activated += ActivateFirst;
            View.DetachedFromVisualTree += (_, _) => window.Activated -= ActivateFirst;
        }

        void ActivateFirst(object? source, EventArgs e) => _activeStream.Select(false);
    }

    private void ConfigureWindow(Window window)
    {
        window.Title = Title(true);
        if (_recipe == RecipeId.WindowFocus)
        {
            window.Activated += (_, _) => _activeStream.Select(true);
        }

        window.RequestedThemeVariant = ThemeVariant.Light;
        window.Width = 440;
        window.Height = 520;
        window.MinWidth = 300;
        window.MinHeight = 340;
        if (_drafts is not null) window.Closing += CheckClose;
        _open.IsEnabled = true;
        _open.Content = Pick("Перейти в B", "Switch to B");
    }

    private async void CheckClose(object? sender, WindowClosingEventArgs args)
    {
        if (_approved || _leaving || args.Cancel || _drafts is null) return;
        args.Cancel = true;
        if (await _drafts.CanCloseAsync() && _window == sender)
        {
            _approved = true;
            Dispatcher.UIThread.Post(() =>
            {
                if (_window == sender) _window?.Close();
            });
        }
    }

    private async void Close()
    {
        if (_window is { } window)
        {
            window.Close();
            return;
        }

        if (_second is not { } pane) return;
        if (_drafts is not null && !await _drafts.CanCloseAsync()) return;
        if (_second != pane) return;
        _panes.Children.Remove(pane.View);
        Reset();
        await pane.Session.DisposeAsync();
    }

    private void Reset()
    {
        _window = null;
        _second = null;
        _editor?.Return();
        _drafts = null;
        _approved = false;
        _activeStream.Select(false);
        _open.IsEnabled = true;
        _open.Content = _recipe == RecipeId.EditorHandoff
            ? Pick("Передать права B", "Transfer rights to B")
            : Pick("Открыть B", "Open B");
        _status.Text = Pick("Сессия B закрыта. Сессия A продолжается.",
            "Session B closed. Session A is still running.");
        Show(false);
    }

    private async void Exit(object? sender, VisualTreeAttachmentEventArgs args)
    {
        _leaving = true;
        if (_window is { } window)
        {
            window.Close();
        }
        else if (_second is { } pane)
        {
            _second = null;
            await pane.Session.DisposeAsync();
        }

        await _first.Session.DisposeAsync();
    }
}
