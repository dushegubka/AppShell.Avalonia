namespace AppShell.Avalonia.Tests.Controls.Drawers;

using System.ComponentModel;
using AwesomeAssertions;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerOwnershipTests
{
    [AvaloniaFact]
    public void CountObserver_CannotAttachTheSameDrawerToAnotherWindow()
    {
        // Arrange
        var first = new AppShell();
        var second = new AppShell();
        var drawer = new DrawerPage();
        Exception? error = null;
        ((INotifyPropertyChanged)first.Drawers).PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(first.Drawers.Count))
            {
                try
                {
                    second.Drawers.Add(drawer);
                }
                catch (InvalidOperationException failure)
                {
                    error = failure;
                }
            }
        };

        // Act
        first.Drawers.Add(drawer);

        // Assert
        error.Should().BeOfType<InvalidOperationException>();
        first.Drawers.Should().ContainSingle().Which.Should().BeSameAs(drawer);
        second.Drawers.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task Back_ClosesDialogBeforeDrawer_AndLeavesPageAlone()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var drawer = new DrawerPage { Drawer = "notes", IsOpen = true };
        f.Shell.Drawers.Add(drawer);
        var confirmation = f.Session.Dialogs.ConfirmAsync("Continue?");
        Dispatcher.UIThread.RunJobs();
        f.Host.HasDialog.Should().BeTrue();

        // Act
        var back = await f.Session.Navigation.GoBackAsync().WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        back.Should().Be(NavigationResult.Completed);
        (await confirmation.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().BeFalse();
        drawer.IsOpen.Should().BeTrue();
        f.Session.Navigation.CanGoBack.Should().BeTrue();
        await f.Session.Navigation.GoBackAsync().WaitAsync(PageScopeNavigationFixture.Timeout);
        drawer.IsOpen.Should().BeFalse();
        f.Session.Navigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task BeforeFirstLayout_BackUsesOpeningOrder()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var left = new DrawerPage { Drawer = "left" };
        var right = new DrawerPage { Drawer = "right", DrawerPlacement = DrawerPlacement.Right };
        f.Shell.Drawers.Add(left);
        f.Shell.Drawers.Add(right);
        right.IsOpen = true;
        left.IsOpen = true;
        f.Resize(800);

        // Act
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        result.Should().Be(NavigationResult.Completed);
        left.IsOpen.Should().BeFalse();
        right.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Escape_FocusOnExternalToolbar_ClosesTheDrawerInThisWindow()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = new DrawerPage { Drawer = "tools", DrawerLayoutBehavior = DrawerLayoutBehavior.Split };
        f.Shell.Drawers.Add(drawer);
        var host = (Border)f.Window.Content!;
        var button = new Button { Content = "tools" };
        f.Window.Content = null;
        f.Window.Content = new Grid { Children = { host, button } };
        f.Resize(760);
        button.Focus(NavigationMethod.Tab).Should().BeTrue();
        drawer.IsOpen = true;
        f.Resize(760);

        // Act
        f.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);

        // Assert
        drawer.IsOpen.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task DuplicateInsertion_IsRejectedBeforeMutation_AndClearReleasesAllPanels()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = new DrawerPage { Drawer = "first", IsOpen = true };
        var sibling = new DrawerPage { Drawer = "second", IsOpen = true };
        var panels = f.Shell.Drawers;
        panels.Add(drawer);
        panels.Add(sibling);
        f.Resize(830);

        // Act
        Action replace = () => panels[1] = drawer;

        // Assert
        replace.Should().Throw<InvalidOperationException>();
        panels.Should().Equal(drawer, sibling);
        panels.Clear();
        drawer.IsAttachedToVisualTree().Should().BeFalse();
        sibling.IsAttachedToVisualTree().Should().BeFalse();
        f.Session.Navigation.CanGoBack.Should().BeFalse();
        panels.Add(drawer);
        drawer.IsAttachedToVisualTree().Should().BeTrue();
    }
}
