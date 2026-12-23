namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class NavigationItemsPresenterTests
{
    [AvaloniaTheory]
    [InlineData(NavigationMenu.Bar)]
    [InlineData(NavigationMenu.Tabs)]
    public async Task Overflow_CustomTemplate_UsesNativeFlyoutAndGuardedSelection(NavigationMenu kind)
    {
        // Arrange
        await using var f = new LayoutFixture();
        AddSections(f);
        var allow = false;
        var theme = new ControlTheme(typeof(Button));
        var presenter = new NavigationItemsPresenter
        {
            OverflowButtonTheme = theme,
            ItemTemplate = new FuncDataTemplate<ShellNavigationItem>((item, _) =>
                new TextBlock { Text = $"Go to {item!.Section.Header}" })
        };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = kind,
            MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => new Border { Child = presenter })
        });
        f.Resize(350);
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
            ValueTask.FromResult(allow))).WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(350);
        var more = presenter.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        var flyout = (MenuFlyout)more.Flyout!;
        var last = (MenuItem)flyout.Items[^1]!;
        var selected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShell.SelectedSectionProperty &&
                ReferenceEquals(change.NewValue, f.Shell.Items[^1]))
            {
                selected.TrySetResult();
            }
        };

        // Act
        last.Command!.Execute(last.CommandParameter);
        f.Resize(350);
        var denied = f.Shell.SelectedSection;
        allow = true;
        last.Command.Execute(last.CommandParameter);
        await selected.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(350);

        // Assert
        more.IsEffectivelyVisible.Should().BeTrue();
        more.Theme.Should().BeSameAs(theme);
        presenter.GetVisualDescendants().OfType<TextBlock>().Should().Contain(t => t.Text == "Go to Mail");
        denied.Should().BeSameAs(f.Main);
        f.Shell.SelectedSection.Should().BeSameAs(f.Shell.Items[^1]);
        more.Classes.Should().Contain("active-section");
        f.Main.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Resize_PresenterRestoresNativePanelAndDropsOverrides()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var presenter = new NavigationItemsPresenter { Spacing = 13, Distribution = NavigationDistribution.Equal };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Spacing = 3 });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 500, MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => presenter)
        });
        f.Resize(480);
        var original = (StackPanel)f.Shell.ItemsPanelRoot!;
        var page = f.Main.CurrentPage;

        // Act
        f.Resize(640);
        var first = original.Children[0];
        var customWidth = first.Bounds.Width;
        var customSpacing = original.Spacing;
        var inside = original.GetVisualAncestors().Contains(presenter);
        f.Resize(480);

        // Assert
        inside.Should().BeTrue();
        customSpacing.Should().Be(13);
        customWidth.Should().BeGreaterThan(250);
        f.Shell.ItemsPanelRoot.Should().BeSameAs(original);
        original.Spacing.Should().Be(3);
        original.IsAttachedToVisualTree().Should().BeTrue();
        f.Main.CurrentPage.Should().BeSameAs(page);
    }

    [AvaloniaFact]
    public async Task SystemBack_ClosesCustomOverflowBeforePoppingPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        AddSections(f);
        var presenter = new NavigationItemsPresenter();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => presenter)
        });
        f.Resize(320);
        await f.Session.Navigation.PushAsync(new ShellPageRequest("detail")).WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(320);
        var more = presenter.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        more.Focus(NavigationMethod.Tab);
        f.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        f.Resize(320);
        more.Flyout!.IsOpen.Should().BeTrue();

        // Act
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        f.Window.RaiseEvent(back);
        f.Resize(320);

        // Assert
        back.Handled.Should().BeTrue();
        more.Flyout.IsOpen.Should().BeFalse();
        f.Main.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Presenter_ToGroupedMenu_ReleasesControlIconsForTheNewRoot()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var icon = new Border { Width = 18, Height = 18 };
        f.Main.Icon = icon;
        f.Other.Group = new SectionGroup { Header = "Tools" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Bar,
            GroupDisplay = GroupDisplay.Flat,
            MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => new NavigationItemsPresenter
            {
                ItemTemplate = new FuncDataTemplate<ShellNavigationItem>((item, _) =>
                    new global::Avalonia.Controls.Presenters.ContentPresenter { Content = item?.Section.Icon })
            })
        });
        f.Resize(390);
        var page = f.Main.CurrentPage;

        // Act
        f.Shell.NavigationLayouts.Clear();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar });
        f.Resize(390);

        // Assert
        icon.IsAttachedToVisualTree().Should().BeTrue();
        f.Main.CurrentPage.Should().BeSameAs(page);
    }

    private static void AddSections(LayoutFixture f)
    {
        for (var index = 0; index < 8; index++)
        {
            f.Shell.Items.Add(new ShellSection
            {
                Id = $"test-{index}", Header = $"Test {index}", Content = new ContentPage()
            });
        }
    }
}
