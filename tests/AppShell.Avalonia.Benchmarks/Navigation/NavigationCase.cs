namespace AppShell.Avalonia.Benchmarks.Navigation;

using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class NavigationCase : IAsyncDisposable
{
    private const string First = "Inbox";
    private const string Second = "Archive";
    private const string Detail = "Details";
    private const string WrongThread = "The navigation callback changed threads.";
    private const string InvalidState = "Unexpected result for {0}, status {1}, tab {2}, depth {3}/{4}.";
    private const string WrongTheme = "Unexpected tab template or transitions.";
    private readonly int _thread = Environment.CurrentManagedThreadId;
    private readonly Action<RenderMarker> _draw;
    private readonly AppShellSession? _session;
    private readonly NavigationPage _first;
    private readonly NavigationPage _second;
    private readonly RenderMarker _inbox;
    private readonly RenderMarker _archive;
    private readonly Mode _mode;
    private readonly List<IDisposable> _listeners = [];
    private readonly AppShellSession? _otherSession;
    private readonly Window? _otherWindow;
    private Operation _operation;

    public NavigationCase(Mode mode, TopLevel owner, Action<RenderMarker> draw,
        Action<ShellNavigationEvent>? listener = null)
    {
        _mode = mode;
        _draw = draw;
        _inbox = new RenderMarker(First, draw);
        _archive = new RenderMarker(Second, draw);
        var root = new ContentPage { Header = First, Content = _inbox };
        root.Navigating += Guard;
        var other = new ContentPage { Header = Second, Content = _archive };

        if (mode == Mode.Native)
        {
            _first = new NavigationPage { Header = First, Content = root, PageTransition = null };
            _second = new NavigationPage { Header = Second, Content = other, PageTransition = null };
            Tabs = new TabControl();
            Tabs.Items.Add(new TabItem { Header = First, Content = _first });
            Tabs.Items.Add(new TabItem { Header = Second, Content = _second });
        }
        else
        {
            _session = new AppShellSession();
            _first = new ShellSection { Id = First, Header = First, Content = root, PageTransition = null };
            _second = new ShellSection { Id = Second, Header = Second, Content = other, PageTransition = null };
            var shell = new Shell { Session = _session, IsAdaptive = false };
            if (mode == Mode.ShellBaseTabs)
            {
                shell.Theme = (ControlTheme)owner.FindResource(typeof(TabControl))!;
            }

            Tabs = shell;
            Tabs.Items.Add(_first);
            Tabs.Items.Add(_second);

            if (mode is Mode.OtherWindow or Mode.OtherWindowIdle)
            {
                _otherSession = new AppShellSession();
                _otherWindow = OpenControlWindow((Window)owner, _otherSession);
            }

            Subscribe(_otherSession ?? _session, mode, listener ?? IgnoreEvent);
        }

        Tabs.PageTransition = null;
        Tabs.TabStripPlacement = Dock.Top;
        Tabs.SelectedIndex = 0;
        Target = _inbox;
    }

    public TabControl Tabs { get; }
    public RenderMarker Target { get; private set; }

    private static Window OpenControlWindow(Window owner, AppShellSession session)
    {
        var shell = new Shell { Session = session, PageTransition = null };
        shell.Items.Add(new ShellSection { Id = First, Header = First, Content = new ContentPage() });
        shell.SelectedIndex = 0;
        var window = new Window
        {
            ShowActivated = false,
            ShowInTaskbar = false,
            Width = 240,
            Height = 220,
            Content = shell
        };
        window.Show(owner);
        return window;
    }

    private static void IgnoreEvent(ShellNavigationEvent value)
    {
    }

    private void Subscribe(AppShellSession session, Mode mode, Action<ShellNavigationEvent> listener)
    {
        var count = mode switch
        {
            Mode.One => 1,
            Mode.Eight or Mode.OtherWindow => 8,
            _ => 0
        };
        for (var index = 0; index < count; index++)
        {
            _listeners.Add(session.NavigationEvents.Subscribe(listener));
        }
    }

    private Task Guard(NavigatingFromEventArgs args)
    {
        if (_operation == Operation.DeferredReject)
        {
            return RejectAfterYield(args);
        }

        args.Cancel = _operation == Operation.Reject;
        return Task.CompletedTask;
    }

    private static async Task RejectAfterYield(NavigatingFromEventArgs args)
    {
        await Task.Yield();
        args.Cancel = true;
    }

    public async Task<NavigationResult> ExecuteAsync(Operation operation)
    {
        _operation = operation;
        var navigator = _session?.Navigation;
        Target = operation == Operation.SelectSecond ? _archive : _inbox;
        if (operation is Operation.SelectFirst or Operation.SelectSecond)
        {
            var first = operation == Operation.SelectFirst;
            if (navigator is not null)
            {
                return await navigator.SelectSectionAsync(new ShellSectionId(first ? First : Second));
            }

            Tabs.SelectedIndex = first ? 0 : 1;
            return NavigationResult.Completed;
        }

        if (operation == Operation.Back)
        {
            if (navigator is not null)
            {
                return await navigator.GoBackAsync();
            }

            return await _first.PopAsync() is null ? NavigationResult.Rejected : NavigationResult.Completed;
        }

        var marker = new RenderMarker(Detail, _draw);
        if (operation == Operation.Push)
        {
            Target = marker;
        }

        if (navigator is not null)
        {
            return await navigator.PushAsync(new ShellPageRequest(marker, Detail));
        }

        var page = new ContentPage { Header = Detail, Content = marker };
        await _first.PushAsync(page);
        return ReferenceEquals(_first.CurrentPage, page) ? NavigationResult.Completed : NavigationResult.Rejected;
    }

    public void Validate(Operation operation, NavigationResult result)
    {
        if (Environment.CurrentManagedThreadId != _thread)
        {
            throw new InvalidOperationException(WrongThread);
        }

        var index = operation == Operation.SelectSecond ? 1 : 0;
        var section = index == 0 ? _first : _second;
        var depth = operation == Operation.Push ? 2 : 1;
        var expected = operation is Operation.Reject or Operation.DeferredReject
            ? NavigationResult.Rejected
            : NavigationResult.Completed;
        if (result != expected || Tabs.SelectedIndex != index || !ReferenceEquals(Tabs.SelectedContent, section) ||
            _first.StackDepth != depth || _second.StackDepth != 1 || section.CurrentPage is not ContentPage page ||
            !ReferenceEquals(page.Content, Target))
        {
            throw new InvalidOperationException(string.Format(InvalidState, operation, result, Tabs.SelectedIndex,
                _first.StackDepth, _second.StackDepth));
        }
    }

    public void ValidateLayout()
    {
        var shellTheme = Tabs is Shell { NavigationItemTemplate: not null };
        if (shellTheme != (_mode is not (Mode.ShellBaseTabs or Mode.Native)) ||
            Tabs.ContainerFromIndex(Tabs.SelectedIndex) is not TabItem { Bounds.Width: > 0, Bounds.Height: > 0 } ||
            Target.Bounds is not { Width: > 0, Height: > 0 } || !Target.IsEffectivelyVisible ||
            Tabs.PageTransition is not null || _first.PageTransition is not null || _second.PageTransition is not null)
        {
            throw new InvalidOperationException(WrongTheme);
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var listener in _listeners)
        {
            listener.Dispose();
        }

        _otherWindow?.Close();
        if (_otherSession is not null)
        {
            await _otherSession.DisposeAsync();
        }

        if (_session is not null)
        {
            await _session.DisposeAsync();
        }
    }
}
