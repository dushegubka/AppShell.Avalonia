namespace AppShell.Avalonia.Overlays.Registration;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Navigation.Registration;

internal static class RegisteredOverlay
{
    private const string MissingOverlayScope =
        "Cannot open '{0}' without PageScopeFactory. Resolve AppShellSession from a window scope after " +
        "AddAppShell() or supply PageScopeFactory when creating the session.";

    private const string MissingOverlayRegistration =
        "Cannot resolve overlay '{0}'. Call AddAppShell() in the assembly containing the overlay " +
        "and use the same container for PageScopeFactory.";

    private const string InvalidOverlayView =
        "The generated overlay target must resolve to an Avalonia control of type '{0}'.";

    private const string OverlayViewAlreadyHosted = "A registered overlay view is already attached to a visual tree.";

    private const string OverlayCleanupFailed = "The registered overlay scope could not be released: {Error}.";

    internal static async Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(OverlayServices services,
        ShellOverlayTarget<TInput, TResult> target,
        Func<Func<OverlayContext<TInput, TResult>, object>, Task<OverlayResult<TResult>>> show,
        Action? onPresented = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        var root = services.Session;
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
                var factory = services.Owner.WindowSession.Configuration.PageScopeFactory ??
                              throw new InvalidOperationException(string.Format(MissingOverlayScope, target.ViewType));
                var created = factory.CreateAsyncScope();
                scope = created;
                var provider = created.ServiceProvider;
                var data = provider.GetService<NavigationScopeContext>() ??
                           throw new InvalidOperationException(string.Format(MissingOverlayRegistration,
                               target.ViewType));
                data.Owner = services.Owner;
                data.Data = context;
                context.RegisteredViewType = target.ViewType;
                context.OnPresented = onPresented;

                var resolved = provider.GetService(target.ViewType) ??
                               throw new InvalidOperationException(string.Format(MissingOverlayRegistration,
                                   target.ViewType));
                if (resolved is not Control view ||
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
                    await ReleaseRegisteredScopeAsync(services, lifetime, displayedView).ConfigureAwait(false);
                }
            }
            finally
            {
                root.EndRegisteredOverlay(release);
            }
        }
    }

    private static async Task ReleaseRegisteredScopeAsync(OverlayServices services, AsyncServiceScope scope,
        Control? view)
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
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(services, OverlayCleanupFailed, exception);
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
