namespace AppShell.Avalonia.Controls.Hosting;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;
using Commands;

/// <summary>Transfers one shell's navigation state across session and visual tree changes.</summary>
internal sealed class ShellAttachment
{
    private readonly AppShell _shell;
    private readonly NavigationBackCommand _back;
    private NavigationContext? _detached;
    private AppShellSession? _defaultSession;

    internal ShellAttachment(AppShell shell, NavigationBackCommand back)
    {
        _shell = shell;
        _back = back;
    }

    internal NavigationContext? Current { get; private set; }

    internal AppShellSession EffectiveSession =>
        _shell.Session ?? LazyInitializer.EnsureInitialized(ref _defaultSession, static () => new AppShellSession());

    internal void Detach()
    {
        var previous = Current;
        _detached = previous;
        Current = null;
        if (previous is not null)
        {
            previous.Navigation.Changed -= OnNavigationChanged;
            previous.Detach(_shell);
        }

        _back.Invalidate();
        _shell.RefreshForwardCommand();
    }

    private const string BusySession =
        "Finish native navigation and close native modal pages before switching sessions.";

    internal AppShellSession? Validate(AppShellSession? next)
    {
        if ((Current ?? _detached) is { } current && next?.Context != current &&
            (_shell.NavigationItems.Any(item => (item.Section.IsNavigating || item.Section.ModalStack.Count != 0) &&
                                                (current.Pages.HasSessionPages(item.Section) ||
                                                 item.Section.RootPageRequest is not null)) ||
             current.Regions?.HasNativeTransition == true))
        {
            throw new InvalidOperationException(BusySession);
        }

        if (Current is not null && next?.Context != Current)
        {
            (next ?? _defaultSession)?.Context.VerifyHost(_shell);
        }

        return next;
    }

    internal void Attach()
    {
        var session = EffectiveSession.Context;
        session.Attach(_shell);
        var previous = Current;
        Current = session;
        var original = previous ?? _detached;
        if (original is not null && original != session)
        {
            original.TransferTo(session);
        }

        _detached = null;
        if (previous is not null && !ReferenceEquals(previous, session))
        {
            previous.Navigation.Changed -= OnNavigationChanged;
            previous.Detach(_shell);
        }

        if (ReferenceEquals(Current, session))
        {
            if (!ReferenceEquals(previous, session))
            {
                session.Navigation.Changed += OnNavigationChanged;
            }

            session.UpdateSelection();
            _back.Invalidate();
            _shell.RefreshForwardCommand();
        }
    }

    private void OnNavigationChanged(object? sender, NavigationSnapshot snapshot) => _back.Invalidate();
}
