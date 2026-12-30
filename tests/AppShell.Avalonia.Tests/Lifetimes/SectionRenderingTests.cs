namespace AppShell.Avalonia.Tests.Lifetimes;

using System.Runtime.CompilerServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class SectionRenderingTests
{
    [AvaloniaTheory]
    [InlineData(true, false, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    [InlineData(false, true, true)]
    public async Task SwitchSection_ClearInactiveContent_ReleasesRenderedView(bool visible, bool detail, bool themed)
    {
        await using var fixture = new LayoutFixture();
        var owner = new Decorator();
        var section = fixture.Main;
        var root = (ContentPage)section.Content!;
        var page = detail ? new ContentPage() : root;
        page.Header = "Document";
        page.Content = owner;
        NavigationPage.SetHasNavigationBar(page, visible);
        if (themed)
        {
            section.Resources[typeof(Button)] = new ControlTheme(typeof(Button))
            {
                Setters =
                {
                    new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<Button>((button, _) =>
                        new Border
                        {
                            Background = Brushes.Teal, Child = new ContentPresenter { Content = button.Content }
                        }))
                }
            };
        }

        fixture.Resize(900);
        if (detail)
        {
            await section.PushAsync(page);
        }

        var previous = Render(fixture, owner);
        var bar = section.GetVisualDescendants().OfType<Control>().Single(x => x.Name == "PART_NavigationBar");
        Assert.Equal(visible, bar.IsEffectivelyVisible);
        if (detail && visible)
        {
            Assert.True(section.GetVisualDescendants().OfType<Button>()
                .Single(x => x.Name == "PART_BackButton").IsEffectivelyVisible);
        }

        // Replace the child after the section leaves the tree, before the next frame.
        fixture.Shell.SelectedItem = fixture.Other;
        Assert.False(owner.IsAttachedToVisualTree());
        owner.Child = null;
        Draw(fixture);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(previous.IsAlive);
        fixture.Shell.SelectedItem = section;
        Draw(fixture);
        Assert.Same(page, section.CurrentPage);
        if (detail)
        {
            await section.PopAsync();
            Assert.Same(root, section.CurrentPage);
        }

        GC.KeepAlive(section);
        GC.KeepAlive(owner);
    }

    [AvaloniaFact]
    public async Task VisibleBar_AfterSwitch_PreservesCommandsHeaderAndNativeBack()
    {
        await using var fixture = new LayoutFixture();
        var section = fixture.Main;
        var root = (ContentPage)section.Content!;
        var transitions = new RecordingTransition();
        var top = new Button { Content = "Save" };
        var bottom = new Button { Content = "Add" };
        var clicked = new List<Button>();
        top.Click += (_, _) => clicked.Add(top);
        bottom.Click += (_, _) => clicked.Add(bottom);
        var detail = new ContentPage { Header = "Document", Content = "Body" };
        NavigationPage.SetTopCommandBar(detail, top);
        NavigationPage.SetBottomCommandBar(detail, bottom);
        NavigationPage.SetHasNavigationBar(detail, true);
        fixture.Resize(900);
        section.PageTransition = transitions;

        await section.PushAsync(detail);
        Draw(fixture);
        fixture.Shell.SelectedItem = fixture.Other;
        Draw(fixture);
        fixture.Shell.SelectedItem = section;
        Draw(fixture);

        Assert.Contains(section.GetVisualDescendants().OfType<TextBlock>(),
            t => t.IsEffectivelyVisible && t.Text == "Document");
        Assert.True(top.IsAttachedToVisualTree() && top.IsEffectivelyVisible);
        Assert.True(bottom.IsAttachedToVisualTree() && bottom.IsEffectivelyVisible);
        var back = section.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_BackButton");
        Click(top);
        Click(bottom);
        Assert.Equal([top, bottom], clicked);
        Click(back);

        Assert.Same(root, section.CurrentPage);
        Assert.False(top.IsAttachedToVisualTree());
        Assert.False(bottom.IsAttachedToVisualTree());
        Assert.Equal([true, false], transitions.Directions);

        void Click(Button button)
        {
            var center = new Point(button.Bounds.Width / 2, button.Bounds.Height / 2);
            var point = button.TranslatePoint(center, fixture.Window)!.Value;
            fixture.Window.MouseDown(point, MouseButton.Left);
            fixture.Window.MouseUp(point, MouseButton.Left);
            Draw(fixture);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Render(LayoutFixture fixture, Decorator owner)
    {
        var view = new Border { Background = Brushes.Blue, Width = 120, Height = 80 };
        owner.Child = new ScrollViewer { Content = view };
        Draw(fixture);
        Assert.True(view.Bounds.Width > 0);
        return new WeakReference(view);
    }

    private static void Draw(LayoutFixture fixture)
    {
        fixture.Window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        Dispatcher.UIThread.RunJobs();
    }
}
