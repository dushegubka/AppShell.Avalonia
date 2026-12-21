namespace AppShell.Avalonia.Tests.Overlays.Toasts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastHoverTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan _duration = TimeSpan.FromSeconds(10);

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Hover_PausesOnlyTheTargetAndPreservesRemainingTime(bool positioned)
    {
        // Arrange
        await using var f = CreateFixture();
        f.Host.PauseToastsOnHover = true;
        var other = f.Session.Toasts.ShowAsync("other", _duration);
        var selected = positioned
            ? f.Session.Toasts.ShowAtAsync(new Point(42, 70), "selected", _duration)
            : f.Session.Toasts.ShowAsync("selected", _duration);
        var point = Center(f, "selected");
        var timer = f.Clock.Timers[1];
        f.Clock.Advance(TimeSpan.FromSeconds(3));

        // Act
        f.Window.MouseMove(point);
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        timer.InvokeCallback();
        f.Clock.Timers[0].InvokeCallback();
        Dispatcher.UIThread.RunJobs();

        // Assert
        timer.IsDisposed.Should().BeTrue();
        selected.IsCompleted.Should().BeFalse();
        (await other.WaitAsync(_timeout)).Should().Be(OverlayDismissal.TimedOut);
        f.Window.MouseMove(default);
        f.Clock.Timers.Should().HaveCount(3);
        f.Clock.Timers[2].Delay.Should().Be(TimeSpan.FromSeconds(7));
        f.Clock.Timers[2].InvokeCallback();
        (await selected.WaitAsync(_timeout)).Should().Be(OverlayDismissal.TimedOut);
    }

    [AvaloniaFact]
    public async Task Setting_DefaultOffAndLiveToggleWhilePointerIsInside()
    {
        // Arrange
        await using var f = CreateFixture();
        var shown = f.Session.Toasts.ShowAsync("first", _duration);
        f.Window.MouseMove(Center(f, "first"));
        f.Host.PauseToastsOnHover.Should().BeFalse();
        f.Clock.Timers.Single().IsDisposed.Should().BeFalse();
        f.Clock.Advance(TimeSpan.FromSeconds(1));

        // Act
        f.Host.PauseToastsOnHover = true;
        Dispatcher.UIThread.RunJobs();
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        f.Host.PauseToastsOnHover = false;
        Dispatcher.UIThread.RunJobs();
        f.Window.MouseMove(default);

        // Assert
        f.Clock.Timers.Should().HaveCount(2);
        f.Clock.Timers[1].Delay.Should().Be(TimeSpan.FromSeconds(9));
        f.Clock.Timers[1].InvokeCallback();
        (await shown.WaitAsync(_timeout)).Should().Be(OverlayDismissal.TimedOut);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Update_HoveredToastWaitsForExitAndHonorsTheNewDuration(bool reset)
    {
        // Arrange
        await using var f = CreateFixture();
        f.Host.PauseToastsOnHover = true;
        var key = new ToastKey("job");
        var shown = f.Session.Toasts.ShowAsync(key, "sync", _duration);
        var point = Center(f, "sync");
        f.Clock.Advance(TimeSpan.FromSeconds(2));
        f.Window.MouseMove(point);

        // Act
        var updated = await f.Session.Toasts.UpdateAsync(key, "done", reset ? _duration : null)
            .WaitAsync(_timeout);
        f.Clock.Advance(TimeSpan.FromMinutes(1));

        // Assert
        updated.Should().BeTrue();
        f.Clock.Timers.Should().ContainSingle().Which.IsDisposed.Should().BeTrue();
        f.Window.MouseMove(default);
        f.Clock.Timers[1].Delay.Should().Be(reset ? _duration : TimeSpan.FromSeconds(8));
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task DemotedWhileHovered_StaysPausedUntilVisibleAgain()
    {
        // Arrange
        await using var f = CreateFixture();
        f.Host.PauseToastsOnHover = true;
        var shown = f.Session.Toasts.ShowAsync("visible", _duration);
        var point = Center(f, "visible");
        f.Clock.Advance(TimeSpan.FromSeconds(4));
        f.Window.MouseMove(point);

        // Act
        f.Host.MaxVisibleToasts = 0;
        f.Window.UpdateLayout();
        f.Window.MouseMove(default);
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        f.Host.MaxVisibleToasts = 1;

        // Assert
        shown.IsCompleted.Should().BeFalse();
        f.Clock.Timers.Should().HaveCount(2);
        f.Clock.Timers[1].Delay.Should().Be(TimeSpan.FromSeconds(6));
    }

    [AvaloniaFact]
    public async Task InteractiveToast_CustomTemplateCanStillBeDismissedWhileHovered()
    {
        // Arrange
        await using var f = CreateFixture();
        f.Host.PauseToastsOnHover = true;
        var custom = new Button { Content = "Reply" };
        f.Host.ToastTemplate = new FuncDataTemplate<OverlayPresentation>((_, _) => custom);
        var shown = f.Session.Toasts.ShowAsync<int, string>(1, static context => context.Input, _duration);
        var point = Center(f, 1);

        // Act
        f.Window.MouseMove(point);
        f.Clock.Timers.Single().IsDisposed.Should().BeTrue();
        f.Host.Toasts.Single().DismissCommand.Execute(null);
        f.Window.MouseMove(default);

        // Assert
        (await shown.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        f.Clock.Timers.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task TouchContact_DoesNotPauseAnExpiringToast()
    {
        // Arrange
        await using var f = CreateFixture();
        f.Host.PauseToastsOnHover = true;
        var shown = f.Session.Toasts.ShowAsync("touch", _duration);
        var point = Center(f, "touch");

        // Act
        var touch = f.Window.TouchBegin(point);
        var paused = f.Clock.Timers.Single().IsDisposed;
        f.Window.TouchEnd(touch, point);

        // Assert
        paused.Should().BeFalse();
        f.Clock.Timers.Should().ContainSingle();
        f.Clock.Timers.Single().InvokeCallback();
        (await shown.WaitAsync(_timeout)).Should().Be(OverlayDismissal.TimedOut);
    }

    [AvaloniaFact]
    public async Task CustomHost_UsesItsOwnToastContainersAndReleasesHoverOnRetemplate()
    {
        // Arrange
        await using var f = CreateFixture();
        f.Host.PauseToastsOnHover = true;
        var original = f.Host.Template;
        f.Host.Template = new FuncControlTemplate<AppShellOverlayHost>((host, _) =>
            new ItemsControl
            {
                ItemsSource = host.Toasts,
                ItemTemplate = host.ToastTemplate
            });
        var shown = f.Session.Toasts.ShowAsync("custom", _duration);
        var point = Center(f, "custom");
        f.Clock.Advance(TimeSpan.FromSeconds(2));

        // Act
        f.Window.MouseMove(point);
        f.Clock.Timers.Single().IsDisposed.Should().BeTrue();
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        f.Host.Template = original;
        f.Window.UpdateLayout();
        f.Window.MouseMove(default);
        Dispatcher.UIThread.RunJobs();

        // Assert
        var live = f.Clock.Timers.Should().ContainSingle(timer => !timer.IsDisposed).Which;
        live.Delay.Should().Be(TimeSpan.FromSeconds(8));
        live.InvokeCallback();
        (await shown.WaitAsync(_timeout)).Should().Be(OverlayDismissal.TimedOut);
    }

    [AvaloniaFact]
    public async Task KeyReplacement_PausesForStationaryMouseAndIgnoresOldCallback()
    {
        // Arrange
        await using var f = CreateFixture();
        f.Host.PauseToastsOnHover = true;
        var key = new ToastKey("job");
        var first = f.Session.Toasts.ShowAsync(key, "first", _duration);
        var point = Center(f, "first");
        f.Window.MouseMove(point);
        f.Clock.Advance(TimeSpan.FromSeconds(2));

        // Act
        var replacement = f.Session.Toasts.ShowAsync(key, "second", _duration);
        Center(f, "second");
        f.Clock.Timers[0].InvokeCallback();
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await first.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        f.Clock.Timers.Should().OnlyContain(timer => timer.IsDisposed);
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        f.Window.MouseMove(default);
        var live = f.Clock.Timers.Should().ContainSingle(timer => !timer.IsDisposed).Which;
        live.Delay.Should().Be(_duration);
        replacement.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CustomHost_LateItemsSourceTracksOnlyTheOwningWindow()
    {
        // Arrange
        await using var other = CreateFixture();
        await using var f = CreateFixture();
        f.Host.PauseToastsOnHover = true;
        var list = new ItemsControl();
        f.Host.Template = new FuncControlTemplate<AppShellOverlayHost>((host, _) =>
        {
            list.ItemTemplate = host.ToastTemplate;
            return list;
        });
        f.Window.UpdateLayout();
        var shown = f.Session.Toasts.ShowAsync("local", _duration);
        var foreign = other.Session.Toasts.ShowAsync("foreign", _duration);

        // Act
        list.ItemsSource = f.Host.Toasts;
        f.Window.MouseMove(Center(f, "local"));
        list.GetRealizedContainers().Single().IsPointerOver.Should().BeTrue("the local toast must be hovered");
        list.TemplatedParent.Should().BeSameAs(f.Host);
        var paused = f.Clock.Timers.Single().IsDisposed;
        list.ItemsSource = other.Host.Toasts;
        f.Window.MouseMove(Center(f, "foreign"));

        // Assert
        paused.Should().BeTrue();
        f.Clock.Timers.Should().ContainSingle(timer => !timer.IsDisposed);
        other.Clock.Timers.Single().IsDisposed.Should().BeFalse();
        shown.IsCompleted.Should().BeFalse();
        foreign.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RemovingForeignCopy_DoesNotResumeToastInItsOwnHost()
    {
        // Arrange
        await using var copy = CreateFixture();
        await using var owner = CreateFixture();
        owner.Host.PauseToastsOnHover = true;
        copy.Host.PauseToastsOnHover = true;
        var list = new ItemsControl { ItemsSource = owner.Host.Toasts };
        copy.Host.Template = new FuncControlTemplate<AppShellOverlayHost>((_, _) => list);
        var shown = owner.Session.Toasts.ShowAsync("owner", _duration);
        copy.Window.UpdateLayout();
        owner.Window.MouseMove(Center(owner, "owner"));
        owner.Clock.Timers.Should().ContainSingle().Which.IsDisposed.Should().BeTrue();
        list.GetRealizedContainers().Should().ContainSingle();

        // Act
        list.ItemsSource = null;
        copy.Window.UpdateLayout();

        // Assert
        owner.Clock.Timers.Should().ContainSingle().Which.IsDisposed.Should().BeTrue();
        owner.Window.MouseMove(default);
        owner.Clock.Timers.Should().ContainSingle(timer => !timer.IsDisposed);
        shown.IsCompleted.Should().BeFalse();
    }

    private static ToastTimingFixture CreateFixture()
    {
        var f = new ToastTimingFixture(2);
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        f.Window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        f.Host.Theme = (ControlTheme)f.Window.FindResource(typeof(AppShellOverlayHost))!;
        return f;
    }

    private static Point Center(ToastTimingFixture fixture, object content)
    {
        Dispatcher.UIThread.RunJobs();
        fixture.Window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var presenter = fixture.Host.GetVisualDescendants().OfType<ContentPresenter>().Single(p =>
            p.Content is OverlayPresentation item && Equals(item.Content, content));
        return presenter.TranslatePoint(new Point(presenter.Bounds.Width / 2, presenter.Bounds.Height / 2),
            fixture.Window)!.Value;
    }
}
