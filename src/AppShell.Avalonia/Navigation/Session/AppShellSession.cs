namespace AppShell.Avalonia.Navigation.Session;

using global::AppShell.Avalonia.Notifications;
using Microsoft.Extensions.DependencyInjection;
using global::Avalonia.Threading;
using Contracts;
using Registration;
using Pages;
using State;
using Events;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Lifetime of one application window. Use INavigator for navigation in the current region.</summary>
/// <remarks>The built-in DI registration lends the window context to page, group and overlay scopes.
/// Disposing a borrowed session never closes the window. Only the owning window scope ends its lifetime.</remarks>
public sealed class AppShellSession : IAsyncDisposable, IOverlayServices
{
    // Only a child scope needs to detach its own listeners while the window stays alive.
    private readonly Lock? _childScopeLock;
    private volatile bool _released;
    private EventHandler<Exception>? _cleanupHandlers;

    internal NavigationContext Context { get; }

    internal AppShellSession(NavigationContext window)
    {
        Context = window;
        _childScopeLock = new Lock();
    }

    public AppShellSession() : this(TimeProvider.System)
    {
    }

    public AppShellSession(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        Context = new NavigationContext(timeProvider);
    }

    /// <summary>Register a stable target when using the generated RegisterRestorablePages without DI.</summary>
    /// <exception cref="ObjectDisposedException">This session or its owning window has closed.</exception>
    public void RegisterForRestore(ShellPageTarget target) => RegisterRestorable(target);

    /// <summary>Register an input target for restoration without a service provider.</summary>
    /// <exception cref="ObjectDisposedException">This session or its owning window has closed.</exception>
    public void RegisterForRestore<TInput>(ShellPageTarget<TInput> target) => RegisterRestorable(target);

    /// <summary>Derive a restored page's reuse key from its decoded input in this window.</summary>
    /// <remarks>The selector runs on a worker during decoding. Make it deterministic and thread-safe.
    /// No arbitrary key objects, animations or duplicate policies are serialized. Restore always rebuilds
    /// the saved stack. Later calls can reuse its entries with a matching key and page group.
    /// The last explicit selector for the same target wins, including for DI and generated targets.</remarks>
    /// <exception cref="ObjectDisposedException">This session or its owning window has closed.</exception>
    public void RegisterForRestore<TInput, TKey>(ShellPageTarget<TInput> target, Func<TInput, TKey> keySelector)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        RegisterRestorable(target, context => ShellPageKey.Create(keySelector(((PageContext<TInput>)context!).Input)));
    }

    private void RegisterRestorable(IReplayTarget target, Func<object?, ShellPageKey>? keySelector = null)
    {
        ObjectDisposedException.ThrowIf(_released, this);
        Context.Configuration.RegisterRestorable(target, keySelector);
    }

    /// <summary>Capture idle sections and named regions. Existing roots are anchors.
    /// Above a root, the first unmarked page ends its branch. Overlays and pending results are excluded.</summary>
    /// <remarks>Input and captured ViewModel state must be detached, immutable values. No storage is accessed.</remarks>
    public async Task<NavigationState<TPayload>> CaptureAsync<TPayload>(IStateCodec<TPayload> codec,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(codec);
        var context = Context.WindowSession;
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(context.WindowToken, cancellationToken);
        var token = lifetime.Token;
        token.ThrowIfCancellationRequested();
        var image = await Dispatcher.UIThread.InvokeAsync(() =>
            (Active: context.Navigation.Current.Section, Sections: StateCapture.Read(context, token)));
        var sections = await Task.Run(() => StateConversion.Encode(image.Sections, codec, token), token)
            .ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var active = image.Active is { Value: { } key } && sections.ContainsKey(key) ? image.Active : null;
        return new NavigationState<TPayload>(active, sections);
    }

    /// <summary>Recreate registered pages in an attached, fresh window. Decode and validate the snapshot
    /// before opening pages. Inactive sections with only an empty root need not exist in the new window.</summary>
    /// <remarks>Validate storage and permissions in the application first. Child hosts may be discovered only
    /// after their parent opens. Completed changes remain committed on failure. Check <see cref="RestoreResult.IsPartial"/>
    /// before retrying. Exceptions and cancellation propagate before the first change. After it, they are
    /// reported as Rejected with the original exception in <see cref="RestoreResult.Error"/>.</remarks>
    public async Task<RestoreResult> RestoreAsync<TPayload>(NavigationState<TPayload> state,
        IStateCodec<TPayload> codec, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(codec);
        var context = Context.WindowSession;
        var outcome = new RestoreResult();
        try
        {
            outcome.Status = await context.Navigator.DispatchAsync(async host =>
            {
                using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(context.AttachmentToken,
                    context.WindowToken, cancellationToken);
                var token = lifetime.Token;
                var targets = context.Configuration.Restoration.Resolve(context);
                var image = await Task.Run(() => StateConversion.Decode(state.Sections, targets, codec, token, outcome),
                    token);
                token.ThrowIfCancellationRequested();
                return image is null
                    ? NavigationResult.UnknownPage
                    : await new StateRestoration(outcome).RestoreAsync(context, host, image, state.ActiveSection,
                        token);
            }, cancellationToken, changesSection: true).ConfigureAwait(false);
        }
        catch (Exception error) when (outcome.HasChanges)
        {
            outcome.Status = NavigationResult.Rejected;
            outcome.Error = error;
        }

        if (outcome.Status == NavigationResult.Completed)
        {
            outcome.Locate(null);
        }

        return outcome;
    }

    public INavigator Navigation => Context.Navigation;
    public INavigationEvents NavigationEvents => Context.NavigationEvents;
    public IDialogService Dialogs => Context.Overlays;
    public IModalService Modals => Context.Overlays;

    /// <summary>Default presentations for nested forms in this window and its regions.</summary>
    public FormPresentations Forms => Context.Configuration.Forms;

    public IBottomSheetService BottomSheets => Context.Overlays;
    public IPopupService Popups => Context.Overlays;
    public IToastService Toasts => Context.Overlays;

    /// <summary>Maximum requests waiting for this stack, excluding the current transition.
    /// The default is 64. Zero allows only immediate dispatch. Overflow returns NavigationResult.QueueFull.</summary>
    public int MaxPendingNavigations
    {
        get => Context.Queue.Limit;
        init => Context.Queue.Limit = value;
    }

    /// <summary>Fallback for Modals and nested forms. Defaults to a dialog. Explicit choices and
    /// per-pair presentation rules take precedence. Dialogs and BottomSheets stay fixed.</summary>
    public ModalPresentation DefaultModalPresentation
    {
        get => Context.WindowSession.Configuration.DefaultModalPresentation;
        init => Context.Configuration.DefaultModalPresentation = value;
    }

    public TimeSpan DefaultToastDuration
    {
        get => Context.Overlays.DefaultToastDuration;
        init => Context.Overlays.DefaultToastDuration = value;
    }

    /// <summary>Borrowed services for unscoped pages. Closing the session drops the reference without disposing the provider.</summary>
    public IServiceProvider? PageServices
    {
        get => Context.Configuration.PageServices;
        init => Context.Configuration.PageServices = value;
    }

    /// <summary>Borrowed factory for page scopes. The session releases the scopes it creates and clears this reference on close.</summary>
    public IServiceScopeFactory? PageScopeFactory
    {
        get => Context.Configuration.PageScopeFactory;
        init => Context.Configuration.PageScopeFactory = value;
    }

    public event EventHandler<Exception>? PageCleanupFailed
    {
        add
        {
            if (_childScopeLock is null)
            {
                Context.PageCleanupFailed += value;
                return;
            }

            lock (_childScopeLock)
            {
                ObjectDisposedException.ThrowIf(_released, this);
                if (_cleanupHandlers is null && value is not null)
                {
                    Context.PageCleanupFailed += ForwardCleanupFailure;
                }

                _cleanupHandlers += value;
            }
        }
        remove
        {
            if (_childScopeLock is null)
            {
                Context.PageCleanupFailed -= value;
                return;
            }

            lock (_childScopeLock)
            {
                _cleanupHandlers -= value;
                if (_cleanupHandlers is null)
                {
                    Context.PageCleanupFailed -= ForwardCleanupFailure;
                }
            }
        }
    }

    private void ForwardCleanupFailure(object? sender, Exception error) =>
        ObserverDelivery.Notify(Volatile.Read(ref _cleanupHandlers), sender, error);

    /// <summary>Wait for page resources already queued for release in this stack.</summary>
    /// <exception cref="InvalidOperationException">The release queue is waiting for the calling operation,
    /// subscription or page disposer to finish.</exception>
    public Task WhenPagesReleasedAsync() => Context.WhenPagesReleasedAsync();

    internal ValueTask DisposeForWindowAsync() =>
        _childScopeLock is null ? Context.DisposeFromOwnerAsync() : DisposeAsync();

    /// <summary>Ends pending navigation and waits for owned resources and event handlers to finish.
    /// A borrowed session releases only its own cleanup subscriptions.</summary>
    /// <remarks>Queued transitions return HostUnavailable. A native navigation check that already started
    /// can finish later. A late approval cannot commit a cancelled Back or reset.</remarks>
    /// <exception cref="InvalidOperationException">Called from a factory, event handler, page disposer or
    /// lifecycle operation that this session must wait for. The session remains open.</exception>
    public ValueTask DisposeAsync()
    {
        if (_childScopeLock is null)
        {
            return Context.DisposeAsync();
        }

        lock (_childScopeLock)
        {
            _released = true;
            if (_cleanupHandlers is not null)
            {
                Context.PageCleanupFailed -= ForwardCleanupFailure;
                _cleanupHandlers = null;
            }
        }

        return ValueTask.CompletedTask;
    }
}
