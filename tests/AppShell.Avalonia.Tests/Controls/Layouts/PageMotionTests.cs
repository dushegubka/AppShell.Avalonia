namespace AppShell.Avalonia.Tests.Controls.Layouts;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class PageMotionTests
{
    private const string Transition = "AppShell.Motion.PageTransition";
    private const string Enabled = "AppShell.Motion.Enabled";

    [AvaloniaFact]
    public async Task Switch_UsesWindowResourceAndRestoresLocalTransitionAfterReenabling()
    {
        await using var f = new LayoutFixture();
        var theme = new RecordingTransition();
        var local = new RecordingTransition();
        f.Window.Resources[Transition] = theme;
        f.Shell.ClearValue(TabControl.PageTransitionProperty);
        f.Resize(900);
        f.Shell.SelectedIndex = 1;
        f.Resize(900);
        Assert.Equal([true], theme.Directions);

        f.Shell.PageTransition = local;
        f.Window.Resources[Enabled] = false;
        f.Shell.SelectedIndex = 0;
        f.Resize(900);
        Assert.Empty(local.Directions);
        f.Window.Resources.Remove(Enabled);
        f.Shell.SelectedIndex = 1;
        f.Resize(900);
        Assert.Equal([true], local.Directions);
        Assert.Same(local, f.Shell.PageTransition);
        f.Shell.ClearValue(TabControl.PageTransitionProperty);
        f.Shell.SelectedIndex = 0;
        f.Resize(900);
        Assert.Equal([true, false], theme.Directions);
    }

    [AvaloniaFact]
    public async Task DisableDuringSectionTransition_CancelsOnlyThatWindow()
    {
        await using var first = new LayoutFixture();
        await using var second = new LayoutFixture(addTheme: false);
        var a = new BlockingPageTransition();
        var b = new BlockingPageTransition();
        foreach (var f in new[] { first, second })
        {
            f.Resize(900);
            f.Shell.PageTransition = f == first ? a : b;
            f.Shell.SelectedIndex = 1;
            f.Resize(900);
        }

        Assert.True(a.Started.Task.IsCompleted && b.Started.Task.IsCompleted);
        first.Window.Resources[Enabled] = false;
        Assert.True(a.Token.IsCancellationRequested);
        Assert.False(b.Token.IsCancellationRequested);
        second.Window.Resources["AppShell.Motion.Duration"] = TimeSpan.Zero;
        Assert.True(b.Token.IsCancellationRequested);
        first.Resize(900);
        Assert.True(first.Other.IsAttachedToVisualTree());
        Assert.False(first.Main.IsAttachedToVisualTree());
    }

    [AvaloniaFact]
    public async Task PushAndBack_RespectResourcesAndExplicitNull()
    {
        await using var f = new LayoutFixture();
        f.Main.ClearValue(NavigationPage.PageTransitionProperty);
        f.Resize(900);
        var transition = new RecordingTransition();
        f.Window.Resources[Transition] = transition;
        var nav = f.Session.Navigation;
        await nav.PushAsync(new ShellPageRequest("detail"));
        await nav.GoBackAsync();
        Assert.Equal([true, false], transition.Directions);
        f.Main.PageTransition = null;
        await nav.PushAsync(new ShellPageRequest("silent"));
        await nav.GoBackAsync();
        Assert.Equal(2, transition.Calls);
    }

    [AvaloniaFact]
    public async Task DisableDuringExplicitTransition_CompletesNavigationAndSuppressesBackAnimation()
    {
        await using var f = new LayoutFixture();
        f.Resize(900);
        var transition = new BlockingPageTransition();
        var back = new RecordingTransition();
        var root = f.Main.CurrentPage;
        var request = new ShellPageRequest("detail")
        {
            Options = new PageOptions { Transitions = new ShellPageTransitions(transition, back) }
        };
        var pending = f.Session.Navigation.PushAsync(request);
        await transition.Started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        f.Window.Resources[Enabled] = false;
        Assert.True(transition.Token.IsCancellationRequested);
        Assert.Equal(NavigationResult.Completed, await pending);
        Assert.NotSame(root, f.Main.CurrentPage);
        await f.Session.Navigation.GoBackAsync();
        Assert.Same(root, f.Main.CurrentPage);
        Assert.Empty(back.Directions);
    }
}
