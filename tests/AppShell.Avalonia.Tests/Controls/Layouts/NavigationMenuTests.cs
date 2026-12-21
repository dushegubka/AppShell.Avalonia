namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Styling;

public sealed class NavigationMenuTests
{
    [AvaloniaFact]
    public async Task CustomTemplate_LayoutOverridesPreserveThemeAndLiveBindings()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var original = new ControlTheme(typeof(Border));
        var wide = new ControlTheme(typeof(Border));
        var source = new Border { Width = 250, Padding = new Thickness(6) };
        var surface = InstallSurface(f.Shell);
        surface.Theme = original;
        surface.CornerRadius = new CornerRadius(8);
        using var width = surface.Bind(Layoutable.WidthProperty, source.GetObservable(Layoutable.WidthProperty));
        using var padding = surface.Bind(Decorator.PaddingProperty, source.GetObservable(Decorator.PaddingProperty));
        f.Resize(520);
        var initialWidth = surface.Width;
        var initialTheme = surface.Theme;

        // Act
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 720, Menu = NavigationMenu.Bar, Width = 360, Padding = new Thickness(12), Theme = wide
        });
        f.Resize(800);
        source.Width = 275;
        source.Padding = new Thickness(9);
        var overriddenWidth = surface.Width;
        var overriddenTheme = surface.Theme;
        var overriddenPadding = surface.Padding;
        f.Resize(520);

        // Assert
        initialWidth.Should().Be(250);
        initialTheme.Should().BeSameAs(original);
        overriddenWidth.Should().Be(360);
        overriddenTheme.Should().BeSameAs(wide);
        overriddenPadding.Should().Be(new Thickness(12));
        surface.Width.Should().Be(275);
        surface.Padding.Should().Be(new Thickness(9));
        surface.CornerRadius.Should().Be(new CornerRadius(8));
        surface.Theme.Should().BeSameAs(original);
        source.Width = 285;
        surface.Width.Should().Be(285);
    }

    [AvaloniaFact]
    public async Task FloatingMenu_ThemeChangesAtRuntime_YieldsDefaultAlignmentToTheme()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var surface = InstallSurface(f.Shell);
        f.Shell.IsNavigationFloating = true;
        f.Resize(520);
        surface.HorizontalAlignment.Should().Be(HorizontalAlignment.Center);
        var theme = new ControlTheme(typeof(Border));

        // Act
        surface.Theme = theme;

        // Assert
        surface.HorizontalAlignment.Should().Be(HorizontalAlignment.Stretch);
        surface.Classes.Should().NotContain("default-surface");
        surface.Theme = null;
        surface.HorizontalAlignment.Should().Be(HorizontalAlignment.Center);
        surface.Classes.Should().Contain("default-surface");
    }

    [AvaloniaFact]
    public async Task FloatingMenu_ThemeChangedByAlignmentCallback_AppliesThemeAlignment()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var surface = InstallSurface(f.Shell);
        f.Resize(520);
        var theme = new ControlTheme(typeof(Border));
        surface.PropertyChanged += (_, change) =>
        {
            if (change.Property == Layoutable.HorizontalAlignmentProperty &&
                surface.HorizontalAlignment == HorizontalAlignment.Center)
            {
                surface.Theme = theme;
            }
        };

        // Act
        f.Shell.IsNavigationFloating = true;

        // Assert
        surface.Theme.Should().BeSameAs(theme);
        surface.HorizontalAlignment.Should().Be(HorizontalAlignment.Stretch);
    }

    [AvaloniaFact]
    public async Task ReentrantLayoutChange_WhenWidthIsRestored_AppliesLatestSettings()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var surface = InstallSurface(f.Shell);
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 720, Menu = NavigationMenu.Bar, Width = 360, Padding = new Thickness(12)
        });
        f.Resize(800);
        surface.PropertyChanged += (_, change) =>
        {
            if (change.Property == Layoutable.WidthProperty && double.IsNaN(surface.Width))
            {
                f.Shell.IsNavigationFloating = true;
            }
        };

        // Act
        f.Resize(520);

        // Assert
        f.Shell.IsNavigationFloating.Should().BeTrue();
        surface.Width.Should().Be(double.NaN);
        surface.HorizontalAlignment.Should().Be(HorizontalAlignment.Center);
        surface.Padding.Should().NotBe(new Thickness(12));
    }

    private static Border InstallSurface(AppShell shell)
    {
        var scroll = new ScrollViewer();
        var surface = new Border { Child = scroll };
        shell.Template = new FuncControlTemplate<AppShell>((_, scope) =>
        {
            var dock = new Decorator { Child = surface };
            scope.Register("PART_NavigationDock", dock);
            scope.Register("PART_NavigationSurface", surface);
            scope.Register("PART_NavigationScroll", scroll);
            return dock;
        });
        return surface;
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task GuardedSelection_PublishesOnlyCommittedChanges(bool allow, bool cancel)
    {
        await using var f = new LayoutFixture();
        f.Resize(760);
        var permission = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var navigation = f.Session.Navigation;
        var timeout = TimeSpan.FromSeconds(2);
        await navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: token =>
        {
            entered.TrySetResult();
            return new ValueTask<bool>(permission.Task.WaitAsync(token));
        })).WaitAsync(timeout);
        var selected = new List<object?>();
        var active = new List<object?>();
        var changes = new List<SectionChanged>();
        var outcome = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Shell.SelectionChanged += (_, args) =>
        {
            if (ReferenceEquals(args.Source, f.Shell))
            {
                selected.Add(f.Shell.SelectedItem);
            }
        };
        f.Shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShell.ActiveItemProperty)
            {
                active.Add(f.Shell.ActiveItem);
            }
        };
        using var sectionChanges = f.Session.NavigationEvents.Subscribe<SectionChanged>(change =>
        {
            changes.Add(change);
            outcome.TrySetResult();
        });
        using var rejections = f.Session.NavigationEvents.Subscribe<NavigationRejected>(_ => outcome.TrySetResult());
        var target = new ShellSectionId(f.Other.Id!);
        using var cancellation = new CancellationTokenSource();

        if (cancel)
        {
            var pending = navigation.SelectSectionAsync(target, cancellation.Token);
            await entered.Task.WaitAsync(timeout);
            cancellation.Cancel();
            Func<Task> wait = () => pending.WaitAsync(timeout);
            await wait.Should().ThrowAsync<OperationCanceledException>();
            selected.Should().BeEmpty();
        }
        else
        {
            f.Shell.SelectedIndex = 1;
            f.Shell.SelectedItem.Should().BeSameAs(f.Other);
            f.Shell.ActiveItem.Should().BeSameAs(f.Main);
            await entered.Task.WaitAsync(timeout);
            permission.TrySetResult(allow);
            await outcome.Task.WaitAsync(timeout);
            if (allow)
            {
                selected.Should().Equal(f.Other, f.Main, f.Other);
            }
            else
            {
                selected.Should().Equal(f.Other, f.Main);
            }
        }

        if (allow && !cancel)
        {
            active.Should().Equal(f.Other);
            changes.Should().ContainSingle().Which.Current.Should().Be(target);
        }
        else
        {
            active.Should().BeEmpty();
            changes.Should().BeEmpty();
            f.Shell.ActiveItem.Should().BeSameAs(f.Main);
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PartialTemplate_ConnectsOnlyItsMenuAndKeepsPagesOnReplacement(bool useDrawer)
    {
        await using var f = new LayoutFixture();
        var scroll = new ScrollViewer();
        var surface = new Border { Child = scroll };
        var rail = new SplitView();
        var drawer = new DrawerPage();
        var toggle = new Button();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = useDrawer ? NavigationMenu.Drawer : NavigationMenu.Rail,
            Placement = Dock.Left,
            ShowExpandButton = !useDrawer
        });
        f.Shell.Template = new FuncControlTemplate<AppShell>((_, scope) =>
        {
            scope.Register("PART_NavigationSurface", surface);
            scope.Register("PART_NavigationScroll", scroll);
            if (useDrawer)
            {
                scope.Register("PART_NavigationDrawer", drawer);
                scope.Register("PART_NavigationToggle", toggle);
                return new Panel { Children = { drawer, toggle } };
            }

            scope.Register("PART_NavigationRail", rail);
            return rail;
        });
        f.Resize(760);
        var navigation = f.Session.Navigation;
        await navigation.PushAsync(new ShellPageRequest("detail")).WaitAsync(TimeSpan.FromSeconds(2));
        var current = f.Main.CurrentPage;

        if (useDrawer)
        {
            drawer.Drawer.Should().BeSameAs(surface);
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            drawer.IsOpen.Should().BeTrue();
        }
        else
        {
            rail.Pane.Should().BeSameAs(surface);
        }

        var customButton = new Button();
        f.Shell.Template = new FuncControlTemplate<AppShell>((shell, _) =>
        {
            customButton.Command = shell.SelectItemCommand;
            customButton.CommandParameter = f.Other;
            return customButton;
        });
        f.Resize(760);

        f.Main.CurrentPage.Should().BeSameAs(current);
        drawer.IsOpen.Should().BeFalse();
        customButton.Command!.Execute(customButton.CommandParameter);
        f.Resize(760);
        f.Shell.ActiveItem.Should().BeSameAs(f.Other);
        f.Main.CurrentPage.Should().BeSameAs(current);
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.Rail, Dock.Right, Orientation.Vertical)]
    [InlineData(NavigationMenu.Bar, Dock.Bottom, Orientation.Horizontal)]
    [InlineData(NavigationMenu.Sidebar, Dock.Left, Orientation.Vertical)]
    [InlineData(NavigationMenu.Tabs, Dock.Top, Orientation.Horizontal)]
    public async Task Menu_UsesTheDeclaredEdgeIconAndSurface(NavigationMenu menu, Dock placement,
        Orientation orientation)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = placement, Menu = menu, IsFloating = true, Padding = new Thickness(7),
            Margin = new Thickness(11), Spacing = 5, CornerRadius = new CornerRadius(14)
        });

        // Act
        f.Resize(760);
        var tab = (TabItem)f.Shell.ContainerFromIndex(0)!;
        var panel = (StackPanel)f.Shell.ItemsPanelRoot!;

        // Assert
        var surface = panel.GetVisualAncestors().OfType<Border>().Should()
            .ContainSingle(x => x.CornerRadius == new CornerRadius(14)).Which;
        surface.Margin.Should().Be(new Thickness(11));
        surface.Padding.Should().Be(new Thickness(7));
        panel.Orientation.Should().Be(orientation);
        panel.Spacing.Should().Be(5);
        tab.GetVisualDescendants().OfType<ContentPresenter>().Should()
            .Contain(p => Equals(p.Content, "M") && p.IsEffectivelyVisible);
        var offset = tab.TranslatePoint(default, f.Shell)!.Value;
        (placement switch
        {
            Dock.Left => offset.X < f.Shell.Bounds.Width / 2,
            Dock.Right => offset.X > f.Shell.Bounds.Width / 2,
            Dock.Top => offset.Y < f.Shell.Bounds.Height / 2,
            _ => offset.Y > f.Shell.Bounds.Height / 2
        }).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Labels_SelectionAndMissingIcon_KeepNamesAndBadgesAvailable()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Badge = "12";
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Shell.NavigationLabels = NavigationLabels.SelectedOnly;
        f.Resize(420);
        var tab = (TabItem)f.Shell.ContainerFromIndex(0)!;
        var header = tab.GetVisualDescendants().OfType<ContentPresenter>().Single(p => Equals(p.Content, "Mail"));

        // Act
        var initiallyVisible = header.IsEffectivelyVisible;
        f.Shell.SelectedIndex = 1;
        f.Resize(420);

        // Assert
        initiallyVisible.Should().BeTrue();
        header.IsEffectivelyVisible.Should().BeFalse();
        ControlAutomationPeer.CreatePeerForElement(tab).GetName().Should().Be("Mail");
        tab.GetVisualDescendants().OfType<ContentPresenter>().Should().Contain(p =>
            Equals(p.Content, "12") && p.IsEffectivelyVisible);
        f.Shell.NavigationLabels = NavigationLabels.Never;
        f.Main.Icon = null;
        f.Resize(420);
        header.IsEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task SamePlacement_UpdatesThemeAndTemplateWithoutRebuildingTheTab()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var template = new FuncDataTemplate<ShellNavigationItem>((item, _) => new TextBlock { Text = item.Section.Id });
        var theme = new ControlTheme(typeof(Border)) { Setters = { new Setter(Visual.OpacityProperty, 0.8d) } };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 640, Menu = NavigationMenu.Tabs, Theme = theme, ItemTemplate = template
        });
        f.Resize(420);
        var first = f.Shell.ContainerFromIndex(0)!;

        // Act
        f.Resize(680);

        // Assert
        f.Shell.ContainerFromIndex(0).Should().BeSameAs(first);
        first.GetVisualDescendants().OfType<TextBlock>().Should().Contain(b => b.Text == "mail");
        first.GetVisualAncestors().OfType<Border>().Should().Contain(b => b.Theme == theme);
        f.Resize(510);
        first.GetVisualDescendants().OfType<TextBlock>().Should().NotContain(b => b.Text == "mail");
    }

    [AvaloniaTheory]
    [InlineData(Dock.Left, DrawerPlacement.Left)]
    [InlineData(Dock.Right, DrawerPlacement.Right)]
    [InlineData(Dock.Bottom, DrawerPlacement.Bottom)]
    [InlineData(Dock.Top, DrawerPlacement.Top)]
    public async Task Drawer_ToggleAndBack_KeepSectionAndCloseBeforeNavigating(Dock side, DrawerPlacement edge)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Drawer, Placement = side });
        f.Resize(540);
        var toggle = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");

        // Act
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(540);
        var drawer = f.Shell.GetVisualDescendants().OfType<DrawerPage>().Single();
        var open = drawer.IsOpen && drawer.IsEffectivelyVisible;
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        f.Window.RaiseEvent(back);
        f.Resize(540);

        // Assert
        drawer.DrawerPlacement.Should().Be(edge);
        open.Should().BeTrue();
        drawer.IsOpen.Should().BeFalse();
        back.Handled.Should().BeTrue();
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }
}
