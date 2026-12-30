namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class OverflowButtonLayoutTests
{
    [AvaloniaFact]
    public async Task CompiledLayout_IconAndCaption_OpenTheNativeMenuAndSelectAHiddenSection()
    {
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Layouts/NavigationLayouts.axaml");
        var resources = new ResourceInclude(uri) { Source = uri }.Loaded;
        var layout = (NavigationLayout)resources["OverflowLayout"]!;
        f.Shell.NavigationLayouts.Add(layout);
        f.Resize(115);
        var button = More(f.Shell);

        button.Content.Should().Be("Actions");
        button.Theme.Should().BeSameAs(layout.OverflowButtonTheme);
        button.GetVisualDescendants().OfType<TextBlock>().Should().Contain(t => t.Text == "Actions");
        var icon = button.GetVisualDescendants().OfType<PathIcon>().Single();
        var path = icon.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Path>().Single();
        path.Data.Should().BeSameAs(icon.Data);
        path.Fill.Should().NotBeNull();
        path.Bounds.Width.Should().BeGreaterThan(0);
        path.Bounds.Height.Should().BeGreaterThan(0);
        var point = icon.TranslatePoint(new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2), f.Window)!.Value;
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(115);

        var menu = (MenuFlyout)button.Flyout!;
        menu.IsOpen.Should().BeTrue();
        var last = (MenuItem)menu.Items[^1]!;
        last.Focus(NavigationMethod.Tab).Should().BeTrue();
        f.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        f.Window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        f.Resize(115);

        menu.IsOpen.Should().BeFalse();
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        button.Classes.Should().Contain("active-section");
        AutomationProperties.GetName(button).Should().Contain("Actions").And.Contain("Team");
    }

    [AvaloniaFact]
    public async Task Resize_RestoresTemplateThemeAndLiveLabelWithoutRecreatingThePage()
    {
        await using var f = new LayoutFixture();
        f.Other.Header = new Border { Width = 600 };
        var layout = new NavigationLayout
        {
            OverflowButtonContent = "Options",
            OverflowButtonContentTemplate = new FuncDataTemplate<string>((_, _) => new Border { Width = 128 }),
            OverflowButtonTheme = new ControlTheme(typeof(Button))
        };
        f.Shell.NavigationLayouts.Add(layout);
        f.Shell.NavigationLayouts.Add(new NavigationLayout { MinWidth = 340 });
        f.Resize(300);
        var page = f.Main.CurrentPage;
        var button = More(f.Shell);
        f.Shell.Resources["AppShell.NavigationOverflowLabel"] = "Ещё";
        f.Resize(300);
        button.Content.Should().Be("Options");
        button.ContentTemplate.Should().BeSameAs(layout.OverflowButtonContentTemplate);
        button.Theme.Should().BeSameAs(layout.OverflowButtonTheme);

        f.Resize(385);
        button.Content.Should().Be("Ещё");
        button.Theme.Should().BeSameAs(f.Shell.FindResource("AppShell.NavigationButton"));
        button.ContentTemplate.Should().BeNull();
        f.Shell.Resources["AppShell.NavigationOverflowLabel"] = "More items";
        f.Resize(385);
        button.Content.Should().Be("More items");
        f.Resize(300);
        More(f.Shell).Content.Should().Be("Options");
        f.Main.CurrentPage.Should().BeSameAs(page);
    }

    [AvaloniaFact]
    public async Task SharedIcon_MovesBetweenFlatAndGroupedButtonsAndKeepsTheLocalizedName()
    {
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "Other sections" };
        f.Shell.Resources["AppShell.NavigationOverflowLabel"] = "Ещё";
        var icon = new PathIcon { Width = 20, Height = 20, Data = Geometry.Parse("M0,0 L20,0 10,20 Z") };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { GroupDisplay = GroupDisplay.Flat, OverflowButtonContent = icon });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 105, OverflowButtonContent = icon });

        foreach (var width in new[] { 95, 115, 95 })
        {
            f.Resize(width);
            var button = More(f.Shell);
            button.Content.Should().BeSameAs(icon);
            icon.IsAttachedToVisualTree().Should().BeTrue();
            AutomationProperties.GetName(button).Should().StartWith("Ещё");
            button.Focus(NavigationMethod.Tab).Should().BeTrue();
            f.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            f.Window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            f.Resize(width);
            var flyout = button.Flyout ?? FlyoutBase.GetAttachedFlyout(button)!;
            flyout.IsOpen.Should().BeTrue();
            flyout.Hide();
        }
    }

    [AvaloniaFact]
    public async Task Presenter_OverridesOnlyTheme_AndFallsBackWhenCleared()
    {
        await using var f = new LayoutFixture();
        var custom = new ControlTheme(typeof(Button));
        var presenter = new NavigationItemsPresenter { OverflowButtonTheme = custom };
        var layout = new NavigationLayout
        {
            MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => presenter),
            OverflowButtonContent = "Sections",
            OverflowButtonTheme = new ControlTheme(typeof(Button))
        };
        f.Shell.NavigationLayouts.Add(layout);
        f.Resize(100);
        var more = More(f.Shell);
        more.Theme.Should().BeSameAs(custom);
        more.Content.Should().Be("Sections");

        presenter.OverflowButtonTheme = null;
        f.Resize(100);
        more.Theme.Should().BeSameAs(layout.OverflowButtonTheme);
    }

    [AvaloniaFact]
    public async Task StandaloneMenu_TemplateReceivesCustomDataAndParticipatesInMeasurement()
    {
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView
            { Width = 270, ItemsSource = new[] { "One", "Two", "Three", "Four", "Five", "Six" } };
        menu.NavigationLayouts.Add(new NavigationLayout());
        f.Shell.Footer = menu;
        f.Resize(670);
        var more = More(menu);
        var flyout = (MenuFlyout)more.Flyout!;
        var hidden = flyout.Items.Count;

        menu.NavigationLayouts[0] = new NavigationLayout
        {
            OverflowButtonContent = 172,
            OverflowButtonContentTemplate = new FuncDataTemplate<int>((width, _) => new Border { Width = width })
        };
        f.Resize(670);

        more.Bounds.Width.Should().BeGreaterThanOrEqualTo(172);
        flyout.Items.Count.Should().BeGreaterThan(hidden);
        var last = (MenuItem)flyout.Items[^1]!;
        last.Command!.Execute(last.CommandParameter);
        menu.SelectedIndex.Should().Be(5);
    }

    private static Button More(Control control) => control.GetVisualDescendants().OfType<Button>()
        .Single(button => button.Name == "PART_OverflowButton" && button.IsEffectivelyVisible);
}
