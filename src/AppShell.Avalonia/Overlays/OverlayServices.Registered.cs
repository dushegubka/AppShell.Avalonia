namespace AppShell.Avalonia.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;

internal sealed partial class OverlayServices
{
    private const string MissingOverlayScope = "Generated overlays require a scope factory on the AppShell session.";

    private const string InvalidOverlayView =
        "The generated overlay target must resolve to an Avalonia control of type '{0}'.";
    private const string OverlayViewAlreadyHosted = "A registered overlay view is already attached to a visual tree.";
    private const string OverlayCleanupFailed = "The registered overlay scope could not be released: {Error}.";
    private readonly object _registeredGate = new();
    private HashSet<Task>? _registeredOperations;

    internal Task WhenRegisteredOverlaysReleasedAsync()
    {
        lock (_registeredGate)
        {
            return _registeredOperations is { Count: > 0 } pending ? Task.WhenAll(pending) : Task.CompletedTask;
        }
    }

    private bool TryBeginRegisteredOverlay(Task operation)
    {
        lock (_registeredGate)
        {
            if (_closed)
            {
                return false;
            }

            (_registeredOperations ??= []).Add(operation);
            return true;
        }
    }

    private void EndRegisteredOverlay(TaskCompletionSource release)
    {
        lock (_registeredGate)
        {
            _registeredOperations!.Remove(release.Task);
            release.TrySetResult();
        }
    }

    Task<OverlayResult<TResult>> IDialogService.ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
        TInput input, CancellationToken cancellationToken) =>
        ShowRegisteredAsync(target, factory => ((IDialogService)this).ShowAsync(input, factory, cancellationToken));

    Task<OverlayResult<TResult>> IModalService.ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
        TInput input, ModalPresentation presentation, CancellationToken cancellationToken) =>
        ShowRegisteredAsync(target,
            factory => ((IModalService)this).ShowAsync(input, factory, presentation, cancellationToken));

    Task<OverlayResult<TResult>> IBottomSheetService.ShowAsync<TInput, TResult>(
        ShellOverlayTarget<TInput, TResult> target,
        TInput input, BottomSheetDetents? detents, CancellationToken cancellationToken) =>
        ShowRegisteredAsync(target, factory => detents is null
            ? ((IBottomSheetService)this).ShowAsync(input, factory, cancellationToken)
            : ((IBottomSheetService)this).ShowAsync(input, factory, detents, cancellationToken));

    Task<OverlayResult<TResult>> IPopupService.ShowAsync<TInput, TResult>(PopupAnchorId anchor,
        ShellOverlayTarget<TInput, TResult> target, TInput input, CancellationToken cancellationToken) =>
        ShowRegisteredAsync(target,
            factory => ((IPopupService)this).ShowAsync(anchor, input, factory, cancellationToken));

    Task<OverlayResult<TResult>> IToastService.ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
        TInput input, TimeSpan? duration, CancellationToken cancellationToken) =>
        ShowRegisteredAsync(target,
            factory => ((IToastService)this).ShowAsync(input, factory, duration, cancellationToken));

    Task<OverlayResult<TResult>> IToastService.ShowAtAsync<TInput, TResult>(Point position,
        ShellOverlayTarget<TInput, TResult> target, TInput input, TimeSpan? duration,
        CancellationToken cancellationToken) =>
        ShowRegisteredAsync(target, factory => ((IToastService)this).ShowAtAsync(position, input,
            factory, duration, cancellationToken));

    private async Task<OverlayResult<TResult>> ShowRegisteredAsync<TInput, TResult>(
        ShellOverlayTarget<TInput, TResult> target,
        Func<Func<OverlayContext<TInput, TResult>, object>, Task<OverlayResult<TResult>>> show)
    {
        ArgumentNullException.ThrowIfNull(target);
        var root = _session ?? this;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!root.TryBeginRegisteredOverlay(release.Task))
        {
            return new OverlayResult<TResult>.Closed(OverlayDismissal.HostClosed);
        }

        AsyncServiceScope? scope = null;
        Control? displayedView = null;
        try
        {
            return await show(context =>
            {
                var factory = _owner.PageScopeFactory ?? throw new InvalidOperationException(MissingOverlayScope);
                var created = factory.CreateAsyncScope();
                scope = created;
                var provider = created.ServiceProvider;
                var data = provider.GetRequiredService<OverlayScopeContext>();
                data.Owner = _owner;
                data.Data = context;

                if (provider.GetRequiredService(target.ViewType) is not Control view ||
                    !target.ViewType.IsInstanceOfType(view))
                {
                    throw new InvalidOperationException(string.Format(InvalidOverlayView, target.ViewType));
                }

                if (view.IsAttachedToVisualTree())
                {
                    throw new InvalidOperationException(OverlayViewAlreadyHosted);
                }

                displayedView = view;
                return view;
            }).ConfigureAwait(false);
        }
        finally
        {
            try
            {
                if (scope is { } lifetime)
                {
                    await ReleaseRegisteredScopeAsync(lifetime, displayedView).ConfigureAwait(false);
                }
            }
            finally
            {
                root.EndRegisteredOverlay(release);
            }
        }
    }

    private async Task ReleaseRegisteredScopeAsync(AsyncServiceScope scope, Control? view)
    {
        try
        {
            await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                if (view is not null)
                {
                    await WaitForViewDetachmentAsync(view);
                }

                await scope.DisposeAsync();
            }).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, OverlayCleanupFailed, exception);
        }
    }

    private static Task WaitForViewDetachmentAsync(Control view)
    {
        if (!view.IsAttachedToVisualTree())
        {
            return Task.CompletedTask;
        }

        // A closing DrawerPage retains the contents until its native pane animation ends.
        var detached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        view.DetachedFromVisualTree += OnDetached;
        return detached.Task;

        void OnDetached(object? sender, VisualTreeAttachmentEventArgs args)
        {
            view.DetachedFromVisualTree -= OnDetached;
            detached.TrySetResult();
        }
    }
}
