namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;
using global::AppShell.Avalonia.Tests.Overlays.Popups;
using Microsoft.Extensions.DependencyInjection;
using global::Avalonia.Headless;
using global::Avalonia.Layout;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.MarkupExtensions;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class PopupAnchorTests
{
    [AvaloniaTheory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public async Task ReusedAnchor_ClosesOldPopupAndResolvesTheNewRowInTheCurrentTheme(double scale)
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var cell = new AnchorView { DataContext = new FilterAnchorsViewModel { Current = fixture.Anchor } };
        fixture.Host.Content = cell;
        var anchor = Assert.IsType<Button>(cell.Children.Single(c => c.Name == "Bound"));
        fixture.Window.SetRenderScaling(scale);
        await fixture.LayoutAsync();
        fixture.Host.Resources["LocalActionWidth"] = 212d;
        anchor.Focus();
        var firstEditor = new TextBox
            { [!Layoutable.WidthProperty] = new DynamicResourceExtension("LocalActionWidth") };
        var first = fixture.Session.Popups.ShowAsync<int, bool>(fixture.Anchor, 1, _ => firstEditor);
        await fixture.LayoutAsync();
        Assert.False(first.IsCompleted);
        Assert.Equal(212d, firstEditor.Bounds.Width, 1);

        var next = new PopupAnchorId("next-row");
        cell.DataContext = new FilterAnchorsViewModel { Current = next };
        Assert.Equal(OverlayDismissal.AnchorUnavailable,
            Assert.IsType<OverlayResult<bool>.Closed>(await first.WaitAsync(TimeSpan.FromSeconds(3))).Reason);
        fixture.Host.Resources["LocalActionWidth"] = 248d;
        var editor = new TextBox { [!Layoutable.WidthProperty] = new DynamicResourceExtension("LocalActionWidth") };
        OverlayContext<int, bool>? current = null;
        var second = fixture.Session.Popups.ShowAsync<int, bool>(next, 2, context =>
        {
            current = context;
            return editor;
        });
        await fixture.LayoutAsync();

        Assert.Equal(248d, editor.Width);
        Assert.Equal(248d, editor.Bounds.Width, 1);
        Assert.Equal(248d, editor.FindResource("LocalActionWidth"));
        Assert.True(editor.Focus());
        current!.Complete(true);
        Assert.IsType<OverlayResult<bool>.Completed>(await second.WaitAsync(TimeSpan.FromSeconds(3)));
        await fixture.LayoutAsync();
        Assert.True(anchor.IsFocused);
    }

    [AvaloniaFact]
    public async Task VirtualizedRow_ScrollingTheAnchorOutOfTheTreeClosesItsPopup()
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var rows = Enumerable.Range(0, 100)
            .Select(i => new FilterAnchorsViewModel { Current = new PopupAnchorId($"row-{i}") }).ToArray();
        var list = new ListBox
        {
            ItemsSource = rows,
            ItemTemplate = new FuncDataTemplate<FilterAnchorsViewModel>((_, _) => new AnchorView()),
            Height = 200
        };
        fixture.Host.Content = list;
        await fixture.LayoutAsync();
        Assert.Null(list.ContainerFromIndex(99));
        var popup = fixture.Session.Popups.ShowAsync<int, bool>(rows[0].Current!.Value, 0, _ => new TextBox());
        await fixture.LayoutAsync();
        Assert.False(popup.IsCompleted);

        list.ScrollIntoView(99);
        await fixture.LayoutAsync();

        Assert.NotNull(list.ContainerFromIndex(99));
        Assert.Equal(OverlayDismissal.AnchorUnavailable,
            Assert.IsType<OverlayResult<bool>.Closed>(await popup.WaitAsync(TimeSpan.FromSeconds(3))).Reason);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NestedOverlayHost_OwnsItsAnchorsEvenWhenIdsMatch(bool outerAnchor)
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);
        await using var childSession = new AppShellSession();
        var child = new Button { Content = "Cell" };
        AppShellOverlayHost.SetPopupAnchor(child, fixture.Anchor);
        var nested = new AppShellOverlayHost { Session = childSession, Content = child, Theme = fixture.Host.Theme };
        var outer = (Button)fixture.Host.Content!;
        fixture.Host.Content = null;
        if (!outerAnchor)
        {
            AppShellOverlayHost.SetPopupAnchor(outer, null);
        }

        fixture.Host.Content = new StackPanel { Children = { outer, nested } };
        await fixture.LayoutAsync();
        var marker = new TextBox();
        var result = fixture.Session.Popups.ShowAsync<int, bool>(fixture.Anchor, 42, _ => marker);
        await fixture.LayoutAsync();

        Assert.Equal(outerAnchor, marker.IsAttachedToVisualTree());
        if (outerAnchor)
        {
            AppShellOverlayHost.SetPopupAnchor(outer, null);
        }

        Assert.Equal(OverlayDismissal.AnchorUnavailable,
            Assert.IsType<OverlayResult<bool>.Closed>(await result.WaitAsync(TimeSpan.FromSeconds(3))).Reason);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpenPopup_WhenAnchorBecomesDisabled_ClosesWithAnchorUnavailable(bool disableParent)
    {
        await using var session = new AppShellSession();
        var anchor = new Button { Content = "Anchor" };
        var parent = new Border { Child = anchor };
        var host = new AppShellOverlayHost
        {
            Session = session,
            Template = new FuncControlTemplate<AppShellOverlayHost>((_, _) => parent)
        };
        var key = new PopupAnchorId("editor");
        AppShellOverlayHost.SetPopupAnchor(anchor, key);
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var draft = new TextBlock();
            var popup = session.Popups.ShowAsync<string, string>(key, "Draft", context =>
            {
                ready.SetResult();
                draft.Text = context.Input;
                return draft;
            });
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout);
            Assert.False(popup.IsCompleted);
            Assert.True(draft.IsAttachedToVisualTree() && draft.IsEffectivelyVisible);
            Assert.Equal("Draft", draft.Text);

            Control disabled = disableParent ? parent : anchor;
            disabled.IsEnabled = false;

            var result = await popup.WaitAsync(TimeSpan.FromSeconds(1));
            Assert.Equal(OverlayDismissal.AnchorUnavailable,
                Assert.IsType<OverlayResult<string>.Closed>(result).Reason);
            Assert.False(draft.IsAttachedToVisualTree());
        }
        finally
        {
            window.Close();
        }
    }
}
