namespace AppShell.Avalonia.Navigation.Pages;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Data.Converters;
using global::Avalonia.Logging;

// NavigationPage and TransitioningContentControl own their presenters. Cancel only
// the effect so that the native operation still commits and retires its old presenter.
internal sealed class PageMotion(IPageTransition transition) : IPageTransition
{
    public static IValueConverter Converter { get; } =
        new FuncValueConverter<IPageTransition?, IPageTransition?>(Wrap);

    internal static IPageTransition? Resolve(NavigationPage section, ShellPageTransitions? options, bool forward)
    {
        if (options is not null)
        {
            return Wrap(forward ? options.Forward : options.Back);
        }

        return Wrap(section.IsSet(NavigationPage.PageTransitionProperty)
            ? section.PageTransition
            : section.FindResource("AppShell.Motion.PageTransition") as IPageTransition);
    }

    private static IPageTransition? Wrap(IPageTransition? value) => value is null ? null : new PageMotion(value);

    public async Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested || (to ?? from) is not Control visual || !Enabled(visual))
        {
            return;
        }

        using var run = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        visual.ResourcesChanged += ResourcesChanged;
        visual.DetachedFromVisualTree += Detached;
        try
        {
            await transition.Start(from, to, forward, run.Token).WaitAsync(run.Token);
        }
        catch (OperationCanceledException) when (run.IsCancellationRequested)
        {
            // The navigation itself is still valid when motion was disabled mid-flight.
        }
        catch (Exception error)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(visual, "Page transition failed: {Error}", error);
        }
        finally
        {
            visual.DetachedFromVisualTree -= Detached;
            visual.ResourcesChanged -= ResourcesChanged;
        }

        void Detached(object? sender, VisualTreeAttachmentEventArgs args) => run.Cancel();

        void ResourcesChanged(object? sender, ResourcesChangedEventArgs args)
        {
            if (!Enabled(visual))
            {
                run.Cancel();
            }
        }
    }

    private static bool Enabled(Control control) =>
        control.FindResource("AppShell.Motion.Enabled") is not false &&
        (control.FindResource("AppShell.Motion.Duration") is not TimeSpan duration || duration > TimeSpan.Zero);
}
