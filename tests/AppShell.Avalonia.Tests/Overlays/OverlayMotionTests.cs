namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Themes;

public sealed class OverlayMotionTests
{
    [AvaloniaFact]
    public async Task ExitHidingThePresenter_DoesNotHideTheNextDialog()
    {
        await using var session = new AppShellSession();
        var transition = new Gate { HideOnExit = true };
        var host = new AppShellOverlayHost { Session = session, DialogTransition = transition };
        var window = new Window { Width = 480, Height = 400, Styles = { new ShellTheme() } };
        var uri = new Uri("avares://AppShell.Avalonia/Themes/AppShellTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(uri) { Source = uri });
        window.Content = host;
        window.Show();
        try
        {
            for (var n = 0; n < 2; n++)
            {
                var pending = session.Dialogs.ConfirmAsync("Apply changes?");
                await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
                Assert.True(Assert.IsAssignableFrom<Control>(transition.Enter).IsEffectivelyVisible);
                host.Dialog!.DismissCommand.Execute(null);
                Assert.False(await pending.WaitAsync(TimeSpan.FromSeconds(3)));
                await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
                Assert.NotNull(transition.Exit);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task CustomDialogTemplate_ExitKeepsSiblingControlsInteractive()
    {
        await using var session = new AppShellSession();
        var transition = new Gate();
        var sibling = new Button { Content = "Page" };
        var host = new AppShellOverlayHost
        {
            Session = session,
            DialogTransition = transition,
            Template = new FuncControlTemplate<AppShellOverlayHost>((owner, scope) =>
            {
                var dialog = new ContentPresenter { Name = AppShellOverlayHost.DialogPresenterPart };
                scope.Register(dialog.Name, dialog);
                dialog.Bind(ContentPresenter.ContentProperty, owner.GetObservable(AppShellOverlayHost.DialogProperty));
                return new Grid { Children = { sibling, dialog } };
            })
        };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            var pending = session.Dialogs.ConfirmAsync("Apply changes?");
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            host.Dialog!.DismissCommand.Execute(null);
            Assert.False(await pending.WaitAsync(TimeSpan.FromSeconds(3)));
            Assert.NotNull(transition.Exit);
            Assert.True(Assert.IsType<Grid>(sibling.Parent).IsHitTestVisible);
        }
        finally
        {
            transition.Done.TrySetResult();
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("complete")]
    [InlineData("fault")]
    [InlineData("zero-duration")]
    [InlineData("disable")]
    [InlineData("replace")]
    [InlineData("detach")]
    public async Task Close_ReleasesInputAndResultBeforeExit(string action)
    {
        await using var session = new AppShellSession();
        var transition = new Gate();
        var host = new AppShellOverlayHost { Session = session };
        host.Resources["AppShell.Motion.DialogTransition"] = transition;
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = (ControlTheme)window.FindResource(typeof(AppShellOverlayHost))!;
        window.Show();
        try
        {
            host.ToastTransition = transition;
            var pending = session.Dialogs.ConfirmAsync("Apply changes?");
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            var view = Assert.IsAssignableFrom<Control>(transition.Enter);
            host.Resources["AppShell.Motion.Enabled"] = false;
            host.Resources["AppShell.Motion.Enabled"] = true;
            Assert.True(transition.EnterCancellation.IsCancellationRequested);
            host.Dialog!.DismissCommand.Execute(null);
            Assert.False(await pending.WaitAsync(TimeSpan.FromSeconds(3)));
            Assert.False(host.HasModal);
            Assert.False(host.IsContentBlocked);
            Assert.True(view.IsEffectivelyVisible);
            Assert.False(view.IsHitTestVisible);
            Assert.False(view.IsEffectivelyEnabled);
            Assert.Same(view, transition.Exit);
            host.ToastTransition = null;
            Assert.False(transition.ExitCancellation.IsCancellationRequested);

            if (action == "replace")
            {
                var next = session.Dialogs.ConfirmAsync("Second");
                await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
                Assert.True(transition.ExitCancellation.IsCancellationRequested);
                Assert.True(view.IsEffectivelyEnabled);
                Assert.True(view.IsHitTestVisible);
                transition.Done.TrySetResult();
                await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
                Assert.True(host.HasDialog);
                host.Dialog!.DismissCommand.Execute(null);
                Assert.False(await next.WaitAsync(TimeSpan.FromSeconds(3)));
            }
            else if (action == "detach")
            {
                window.Content = null;
                Assert.True(transition.ExitCancellation.IsCancellationRequested);
            }
            else if (action == "disable")
            {
                host.Resources["AppShell.Motion.Enabled"] = false;
            }
            else if (action == "zero-duration")
            {
                host.Resources["AppShell.Motion.Duration"] = TimeSpan.Zero;
            }
            else if (action == "fault")
            {
                transition.Done.TrySetException(new InvalidOperationException("Exit failed."));
            }
            else
            {
                transition.Done.TrySetResult();
            }

            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            Assert.False(view.IsAttachedToVisualTree() && view.IsEffectivelyVisible);
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class Gate : IPageTransition
    {
        internal bool HideOnExit { get; init; }
        internal Visual? Enter { get; private set; }
        internal CancellationToken EnterCancellation { get; private set; }
        internal Visual? Exit { get; private set; }
        internal CancellationToken ExitCancellation { get; private set; }
        internal TaskCompletionSource Done { get; } = new();

        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            if (to is not null)
            {
                Enter = to;
                EnterCancellation = cancellationToken;
                return Task.Delay(Timeout.Infinite, cancellationToken);
            }

            Exit = from;
            if (HideOnExit)
            {
                from!.IsVisible = false;
                return Task.CompletedTask;
            }

            ExitCancellation = cancellationToken;
            return Done.Task.WaitAsync(cancellationToken);
        }
    }
}
