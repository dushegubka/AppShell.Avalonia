namespace AppShell.Avalonia.SampleApp.Views.Showcase;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using static global::AppShell.Avalonia.SampleApp.Views.Showcase.ShowcaseUi;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::Avalonia.Threading;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class MailWorkspace : Grid, IAsyncDisposable
{
    public ValueTask DisposeAsync() => _session.DisposeAsync();

    private readonly AppShellSession _session = new();
    private readonly MailList _inbox;
    private readonly MailInspector _inspector;
    private readonly Button _summary;
    private readonly TextBlock _route = Label("Inbox", 14, false, Brushes.White);
    private readonly Border _reader;
    private readonly TextBlock _status = Label(Pick("Ответ отправлен", "Reply sent"), 14, true, Accent);
    private MailMessage? _current;
    private bool _singlePane;
    private bool _initialized;
    private bool? _inspectorOpen;
    private bool _busy;

    internal event Action? Changed;

    internal bool CanGoBack => _session.Navigation.Current.CanGoBack;

    internal MailWorkspace()
    {
        Background = Brushes.White;
        ClipToBounds = true;
        ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto");
        RowDefinitions = new RowDefinitions("*,Auto");
        _inbox = new MailList(Open);
        var empty = Label(Pick("Выберите письмо", "Select a message"), 17, false, Secondary);
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        var section = new ShellSection { Id = "inbox", Header = Pick("Входящие", "Inbox"), Content = Page(empty) };
        NavigationPage.SetHasNavigationBar(section, false);
        Shell.SetIsNavigationVisible(section, false);
        Shell.SetIsHeaderVisible(section, false);
        var shell = new Shell
        {
            Session = _session,
            Items = { section },
            SelectedIndex = 0,
            HandleSystemBack = false
        };
        _status.IsVisible = false;
        _status.Margin = new Thickness(20, 8);
        _reader = new Border
        {
            BorderBrush = Line,
            BorderThickness = new Thickness(1, 0, 0, 0),
            Child = new Grid
            {
                RowDefinitions = new RowDefinitions("*,Auto"),
                Children = { shell, _status.Place(row: 1) }
            }
        };
        _summary = ActionButton(new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children = { _route, Icon("M6,15 L12,9 18,15", Brushes.White).Place(1) }
        }, ToggleInspector);
        _summary.Background = Night;
        _summary.HorizontalAlignment = HorizontalAlignment.Stretch;
        _summary.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _summary.Padding = new Thickness(17, 10);
        _summary.Margin = new Thickness(9, 6);
        Grid.SetColumnSpan(_summary, 3);

        _inspector = new MailInspector(ToggleInspector);
        Children.Add(_inbox);
        Children.Add(_reader.Place(1));
        Children.Add(_summary.Place(row: 1));
        Children.Add(_inspector.Place(2));

        _session.Navigation.Changed += (_, snapshot) => Inspect(snapshot);
        SizeChanged += (_, _) => LayoutPanes();
        Loaded += (_, _) => LayoutPanes();
    }

    private static ContentPage Page(Control content)
    {
        var page = new ContentPage { Content = content, Background = Brushes.White };
        Shell.SetIsNavigationVisible(page, false);
        Shell.SetIsHeaderVisible(page, false);
        NavigationPage.SetHasNavigationBar(page, false);
        return page;
    }

    internal void ToggleInspector()
    {
        _inspectorOpen = !_inspector.IsVisible;
        LayoutPanes();
    }

    internal void ToggleSplit()
    {
        _singlePane = !_singlePane;
        LayoutPanes();
    }

    internal async void Inbox()
    {
        if (_current is not null && _session.Navigation.Current.CurrentContent is not MailReader)
        {
            if (!await Navigate(() => _session.Navigation.GoBackAsync(), "Back"))
                return;
        }

        if (CanGoBack)
            Back();
    }

    internal void Back() => _ = Navigate(() => _session.Navigation.GoBackAsync(), "Back");

    private async void Open(MailMessage message)
    {
        if (_busy)
            return;

        if (_current is not null && _session.Navigation.Current.CurrentContent is not MailReader)
        {
            if (!await Navigate(() => _session.Navigation.GoBackAsync(), "Back"))
                return;
        }

        if (message == _current)
            return;

        var reader = new MailReader(message,
            () => Push(MailReader.Plan(Back)),
            () => Push(MailReader.Reply(message, Sent)));
        _status.IsVisible = false;
        var request = new ShellPageRequest(Page(reader));
        if (CanGoBack)
            await Navigate(() => _session.Navigation.ReplaceAsync(request), "Replace");
        else
            await Navigate(() => _session.Navigation.PushAsync(request), "Push");
    }

    private void Push(Control control)
    {
        _status.IsVisible = false;
        _ = Navigate(() => _session.Navigation.PushAsync(new ShellPageRequest(Page(control))), "Push");
    }

    private async void Sent(string text)
    {
        if (await Navigate(() => _session.Navigation.GoBackAsync(), "Back"))
        {
            if (_session.Navigation.Current.CurrentContent is MailReader reader)
                reader.AppendReply(text);
            _status.IsVisible = true;
            _inspector.Record("Reply");
        }
    }

    private async Task<bool> Navigate(Func<Task<NavigationResult>> operation, string name)
    {
        if (_busy)
            return false;

        _busy = true;
        try
        {
            var result = await operation();
            _inspector.Record(result == NavigationResult.Completed ? name : result.ToString());
            return result == NavigationResult.Completed;
        }
        catch (OperationCanceledException)
        {
            _inspector.Record("Canceled");
            return false;
        }
        finally
        {
            _busy = false;
        }
    }

    private void Inspect(NavigationSnapshot snapshot)
    {
        if (!snapshot.CanGoBack)
        {
            _current = null;
            _status.IsVisible = false;
            _inspector.Update("AppShell", "Inbox");
            _route.Text = "AppShell  /  Inbox";
        }
        else if (snapshot.CurrentContent is MailReader reader)
        {
            _current = reader.Message;
            _inspector.Update("AppShell", "Inbox", "Reader", "MessagePage");
            _route.Text = "Reader  /  MessagePage";
        }
        else
        {
            var destination = (snapshot.CurrentContent as Control)?.Name ?? "Page";
            _inspector.Update("AppShell", "Inbox", "MessagePage", destination);
            _route.Text = "Reader  /  " + destination;
        }

        _inbox.Highlight(_current);
        LayoutPanes();
        Changed?.Invoke();
    }

    private void LayoutPanes()
    {
        var width = Bounds.Width;
        var phone = width < 515;
        var split = width >= 650 && !_singlePane;
        var docked = width >= (split ? 925 : 625);
        _inspector.IsVisible = _inspectorOpen ?? (width >= 925);
        _inspector.Width = docked ? Math.Clamp(width * 0.30, 275, 345) : Math.Min(width, 340);
        _inspector.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(_inspector, docked ? 2 : 0);
        Grid.SetColumnSpan(_inspector, docked ? 1 : 3);
        _summary.IsVisible = phone && !_inspector.IsVisible;
        _inbox.IsVisible = split || !CanGoBack;
        _inbox.Width = split ? Math.Clamp(width * 0.305, 273, 360) : double.NaN;
        Grid.SetColumnSpan(_inbox, split ? 1 : 2);
        _reader.IsVisible = split || CanGoBack;
        _reader.BorderThickness = new Thickness(split ? 1 : 0, 0, 0, 0);
        if (!_initialized && IsLoaded && width > 0)
        {
            _initialized = true;
            _inspector.Record("Inbox");
            Inspect(_session.Navigation.Current);
            if (split)
                Dispatcher.UIThread.Post(() => Open(_inbox.Messages[0]));
        }
    }
}
