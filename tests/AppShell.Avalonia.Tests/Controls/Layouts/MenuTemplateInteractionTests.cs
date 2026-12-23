namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class MenuTemplateInteractionTests
{
    [AvaloniaFact]
    public async Task Overflow_FloatingBar_RoundsMoreWithoutShrinkingItsHitTarget()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { IsFloating = true });
        for (var index = 0; index < 8; index++)
        {
            f.Shell.Items.Add(new ShellSection { Id = $"section-{index}", Header = $"Section {index}" });
        }

        // Act
        f.Resize(390);
        var more = f.Shell.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == "PART_OverflowButton" && button.IsEffectivelyVisible);

        // Assert
        more.CornerRadius.TopLeft.Should().BeGreaterThanOrEqualTo(24);
        more.Bounds.Height.Should().BeGreaterThanOrEqualTo(48);
        more.Bounds.Width.Should().BeGreaterThanOrEqualTo(48);
    }

    [AvaloniaFact]
    public async Task Resize_MenuHasFocus_TransfersFocusToCommittedCustomButton()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Placement = Dock.Left, Menu = NavigationMenu.Sidebar });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 720, Placement = Dock.Left, Menu = NavigationMenu.Sidebar,
            MenuTemplate = ReadLayout().MenuTemplate
        });
        f.Resize(700);
        f.Shell.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab).Should().BeTrue();

        // Act
        f.Resize(740);
        var focused = FindButton(f, f.Main).IsFocused;
        f.Resize(700);

        // Assert
        focused.Should().BeTrue();
        f.Shell.ContainerFromIndex(0)!.IsFocused.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task LocalControlTemplate_WithoutMenuHost_KeepsNativeHeadersAndAvailability()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(ReadLayout());
        f.Resize(800);
        var source = new Uri("avares://AppShell.Avalonia.Tests/Controls/Layouts/NavigationLayouts.axaml");
        var resources = new ResourceInclude(source) { Source = source }.Loaded;

        // Act
        f.Shell.Template = (IControlTemplate)resources["NativeHeaders"]!;
        f.Resize(810);
        TabbedPage.SetIsTabEnabled(f.Other, false);

        // Assert
        var tab = (TabItem)f.Shell.ContainerFromIndex(1)!;
        tab.Header.Should().NotBeNull();
        tab.IsEnabled.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(PointerType.Touch)]
    [InlineData(PointerType.Pen)]
    public async Task CompiledTemplate_ContactSelectsTheBoundSection(PointerType type)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(ReadLayout());
        f.Resize(900);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var button = FindButton(f, f.Other);
        var point = button.TranslatePoint(new Rect(button.Bounds.Size).Center, f.Window)!.Value;

        // Act
        if (type == PointerType.Touch)
        {
            using var touch = f.Window.TouchBegin(point);
            f.Window.TouchEnd(touch, point);
        }
        else
        {
            using var pen = new Pointer(Pointer.GetNextFreeId(), type, true);
            var target = f.Window.InputHitTest(point)!;
            var hover = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other);
            var down = new PointerPointProperties(RawInputModifiers.LeftMouseButton,
                PointerUpdateKind.LeftButtonPressed);
            var up = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
            target.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, target, pen, f.Window, point, 1,
                hover, KeyModifiers.None));
            f.Shell.SelectedSection.Should().BeSameAs(f.Main);
            target.RaiseEvent(new PointerPressedEventArgs(target, pen, f.Window, point, 2, down, KeyModifiers.None));
            target.RaiseEvent(new PointerReleasedEventArgs(target, pen, f.Window, point, 3, up,
                KeyModifiers.None, MouseButton.Left));
        }

        f.Resize(900);

        // Assert
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
    }

    [AvaloniaFact]
    public async Task TouchDrag_LongCustomMenu_ScrollsWithoutSelecting()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(ReadLayout());
        for (var index = 0; index < 18; index++)
        {
            f.Shell.Items.Add(new ShellSection { Id = $"section-{index}", Header = $"Section {index}" });
        }

        f.Resize(900);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var viewer = FindButton(f, f.Other).GetVisualAncestors().OfType<ScrollViewer>()
            .Single(s => s.Name == "PART_NavigationScroll");
        viewer.IsScrollInertiaEnabled = false;
        var point = viewer.TranslatePoint(new Point(42, 340), f.Window)!.Value;

        // Act
        using var touch = f.Window.TouchBegin(point);
        f.Window.TouchMove(touch, point - new Vector(0, 40));
        f.Window.TouchMove(touch, point - new Vector(0, 90));
        f.Window.TouchEnd(touch, point - new Vector(0, 90));
        f.Resize(900);

        // Assert
        viewer.Offset.Y.Should().BePositive();
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    [AvaloniaFact]
    public async Task Drawer_CustomTemplate_FocusesSelectedButtonAndReturnsFocusOnBack()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Drawer, Placement = Dock.Left, MenuTemplate = ReadLayout().MenuTemplate
        });
        f.Resize(700);
        f.Shell.SelectItemCommand.Execute(f.Other);
        f.Resize(700);
        var toggle = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");
        toggle.Focus(NavigationMethod.Tab);

        // Act
        f.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        f.Resize(700);
        var focused = FindButton(f, f.Other).IsFocused;
        await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(700);

        // Assert
        focused.Should().BeTrue();
        toggle.IsFocused.Should().BeTrue();
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TemplateChange_RealIconMovesBetweenBuiltInAndCustomItems(bool startCustom)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var icon = new Border { Width = 16, Height = 16 };
        f.Main.Icon = icon;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 600, Menu = NavigationMenu.Sidebar, Placement = Dock.Left,
            MenuTemplate = ReadLayout().MenuTemplate
        });
        f.Resize(startCustom ? 840 : 540);

        // Act
        f.Resize(startCustom ? 540 : 840);

        // Assert
        var target = startCustom ? f.Shell.ContainerFromIndex(0)! : FindButton(f, f.Main);
        icon.GetVisualAncestors().Should().Contain(target);
    }

    [AvaloniaFact]
    public async Task SecondaryMenu_SwitchToPresenter_RestoresFocusOnSelectedTab()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView { ItemsSource = new[] { "One", "Two" }, SelectedIndex = 1 };
        var button = new Button { Content = "Menu" };
        menu.NavigationLayouts.Add(new NavigationLayout
        {
            MenuTemplate = new FuncDataTemplate<ShellNavigationView>((_, _) => button)
        });
        menu.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 640,
            MenuTemplate = new FuncDataTemplate<ShellNavigationView>((_, _) => new NavigationItemsPresenter())
        });
        f.Shell.Header = menu;
        f.Resize(520);
        button.Focus(NavigationMethod.Tab).Should().BeTrue();

        // Act
        f.Resize(840);

        // Assert
        menu.SelectedIndex.Should().Be(1);
        menu.ContainerFromIndex(1)!.IsFocused.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task SecondaryMenu_ReceivesItsOwnSelectorAndRestoresBuiltInContent()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView { ItemsSource = new[] { "One", "Two" }, SelectedIndex = 0 };
        var template = new FuncDataTemplate<ShellNavigationView>((_, _) => new Button());
        menu.NavigationLayouts.Add(new NavigationLayout { MenuTemplate = template });
        f.Shell.Header = menu;
        f.Resize(800);

        // Act
        var button = menu.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.DataContext, menu)
                                                                              && b.Name is null);
        menu.SelectedIndex = 1;
        menu.NavigationLayouts.Clear();
        f.Resize(810);

        // Assert
        button.IsAttachedToVisualTree().Should().BeFalse();
        menu.ContainerFromIndex(1)!.IsAttachedToVisualTree().Should().BeTrue();
        menu.SelectedIndex.Should().Be(1);
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    private static Button FindButton(LayoutFixture f, ShellSection section) =>
        f.Shell.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.CommandParameter, section));

    private static NavigationLayout ReadLayout()
    {
        var source = new Uri("avares://AppShell.Avalonia.Tests/Controls/Layouts/NavigationLayouts.axaml");
        var resources = new ResourceInclude(source) { Source = source }.Loaded;
        var template = (IDataTemplate)resources["MenuLayout"]!;
        return ((AppShell)template.Build(null)!).NavigationLayouts.Single();
    }
}
