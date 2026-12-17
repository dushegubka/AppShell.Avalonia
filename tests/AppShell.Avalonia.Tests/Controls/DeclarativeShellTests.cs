namespace AppShell.Avalonia.Tests.Controls;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;

public sealed class DeclarativeShellTests
{
    [AvaloniaFact]
    public void TabStripPlacement_ClearingExplicitSide_RestoresAdaptiveLayout()
    {
        // Arrange
        var shell = new AppShell { TabStripPlacement = Dock.Right };
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new ShellTheme());
        try
        {
            // Act
            window.Show();
            window.UpdateLayout();

            // Assert
            shell.TabStripPlacement.Should().Be(Dock.Right);
            shell.ClearValue(TabControl.TabStripPlacementProperty);
            shell.TabStripPlacement.Should().Be(Dock.Bottom);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void OverflowTemplate_CanBeReusedIndependentlyByTwoShells()
    {
        // Arrange
        var theme = new Uri("avares://AppShell.Avalonia/Themes/AppShellTheme.axaml");
        var resources = new ResourceInclude(theme) { Source = theme };

        // Act
        var panel = resources.Loaded["AppShell.NavigationOverflowPanelTemplate"].Should()
            .BeAssignableTo<global::Avalonia.Controls.ITemplate<Panel>>().Which;

        // Assert
        panel.Build().Should().NotBeSameAs(panel.Build());
    }

    [AvaloniaTheory]
    [InlineData(Dock.Top)]
    [InlineData(Dock.Bottom)]
    [InlineData(Dock.Left)]
    [InlineData(Dock.Right)]
    public void TabStripPlacement_ExplicitValueSurvivesAdaptiveResize(Dock placement)
    {
        // Arrange
        var shell = new AppShell { TabStripPlacement = placement };
        shell.Items.Add(new ShellSection { Header = "Home" });
        var viewport = new Border { Width = 480, Child = shell };
        var window = new Window { Content = viewport, Width = 1040, Height = 400 };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            // Assert
            shell.TabStripPlacement.Should().Be(placement);

            // Act
            viewport.Width = 1000;
            window.UpdateLayout();
            shell.Bounds.Width.Should().Be(1000);

            // Assert
            shell.TabStripPlacement.Should().Be(placement);

            // Act
            shell.ClearValue(TabControl.TabStripPlacementProperty);

            // Assert
            shell.TabStripPlacement.Should().Be(Dock.Left);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TabStripPlacement_StyleSetterWinsAcrossAdaptiveResize()
    {
        // Arrange
        var shell = new AppShell();
        shell.Items.Add(new ShellSection { Header = "Home" });
        var viewport = new Border { Width = 480, Child = shell };
        var window = new Window { Content = viewport, Width = 1040, Height = 400 };
        window.Styles.Add(new ShellTheme());
        window.Styles.Add(new Style(static selector => selector.OfType<AppShell>())
        {
            Setters = { new Setter(TabControl.TabStripPlacementProperty, Dock.Right) }
        });
        window.Show();
        try
        {
            // Assert
            shell.TabStripPlacement.Should().Be(Dock.Right);

            // Act
            viewport.Width = 1000;
            window.UpdateLayout();

            // Assert
            shell.TabStripPlacement.Should().Be(Dock.Right);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OverflowMenu_KeepsTheSelectedSectionAndItsStackWhenWidthChanges(bool rejectSelection)
    {
        var template = LoadDeclarativeShellTemplate();
        var application = Application.Current!;
        var baseTheme = new ShellTheme();
        application.Styles.Add(baseTheme);
        var shell = Assert.IsType<AppShell>(template.Build(null));
        var documents = new ShellSection
        {
            Id = "documents",
            Header = "Document history",
            Content = new ContentPage()
        };
        shell.Items.Add(documents);
        var viewport = new Border { Width = 1000, Child = shell };
        var window = new Window { Width = 1000, Height = 400, Content = viewport };
        try
        {
            window.Show();
            window.UpdateLayout();
            shell.ActiveItem = documents;
            documents.PageTransition = null;
            var editor = new TextBox { Text = "Draft" };
            Assert.Equal(NavigationResult.Completed,
                await shell.ShellNavigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
                    new ShellPageContent(editor, CanLeaveAsync: _ => ValueTask.FromResult(!rejectSelection))))));

            viewport.Width = 240;
            window.UpdateLayout();

            var more = Assert.Single(window.GetVisualDescendants().OfType<Button>(), button =>
                button.Name == "PART_OverflowButton" && button.IsEffectivelyVisible);
            var menu = Assert.IsType<MenuFlyout>(more.Flyout);
            var activeItem = Assert.Single(menu.Items.OfType<MenuItem>(), item =>
                ReferenceEquals(item.CommandParameter, documents));
            Assert.Contains("Document history", AutomationProperties.GetName(more));
            Assert.IsType<TextBlock>(activeItem.Icon);
            Assert.Same(documents, shell.ActiveItem);
            Assert.Same(editor, shell.ShellNavigation.Current.CurrentContent);
            Assert.Equal(3, shell.Items.Count);
            var hiddenTab = Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(2));
            Assert.False(hiddenTab.Focusable);
            Assert.Same(more, KeyboardNavigation.GetTabOnceActiveElement(shell.ItemsPanelRoot!));
            Assert.True(editor.Focus());
            Assert.Same(more, KeyboardNavigation.GetTabOnceActiveElement(shell.ItemsPanelRoot!));
            Assert.True(ControlAutomationPeer.CreatePeerForElement(hiddenTab).IsOffscreen());

            menu.ShowAt(more);
            Assert.True(menu.IsOpen);
            var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(back);
            Assert.True(back.Handled);
            Assert.False(menu.IsOpen);
            Assert.Same(editor, shell.ShellNavigation.Current.CurrentContent);

            var settings = Assert.Single(menu.Items.OfType<MenuItem>(), item =>
                Equals(item.Header, "Settings"));
            Assert.IsAssignableFrom<System.Windows.Input.ICommand>(settings.Command).Execute(settings.CommandParameter);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new ShellSectionId(rejectSelection ? "documents" : "settings"),
                shell.ShellNavigation.Current.Section);

            shell.ActiveItem = documents;
            Assert.True(more.Focus());
            shell.IsAdaptive = false;
            shell.TabStripPlacement = Dock.Bottom;
            viewport.Width = 1000;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(), button =>
                button.Name == "PART_OverflowButton" && button.IsEffectivelyVisible);
            var visibleTab = Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(2));
            Assert.True(visibleTab.Focusable);
            Assert.Same(visibleTab, window.FocusManager?.GetFocusedElement());
            Assert.False(ControlAutomationPeer.CreatePeerForElement(visibleTab).IsOffscreen());
            Assert.Same(documents, shell.ActiveItem);
            Assert.Same(editor, shell.ShellNavigation.Current.CurrentContent);
        }
        finally
        {
            window.Close();
            application.Styles.Remove(baseTheme);
        }
    }

    [AvaloniaFact]
    public void NavigationHeader_UsesSpacingOnlyBetweenPresentContents()
    {
        var template = LoadDeclarativeShellTemplate();
        var application = Application.Current!;
        var baseTheme = new ShellTheme();
        application.Styles.Add(baseTheme);
        var shell = Assert.IsType<AppShell>(template.Build(null));
        var window = new Window { Width = 480, Height = 400, Content = shell };
        var theme = new Uri("avares://AppShell.Avalonia/Themes/AppShellTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        try
        {
            window.Show();
            window.UpdateLayout();
            var tab = Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(0));
            var section = Assert.IsType<ShellSection>(shell.Items[0]);
            var row = Assert.Single(tab.GetVisualDescendants().OfType<StackPanel>(), panel =>
                panel.Name == "NavigationHeader");
            var title = Assert.IsType<ContentPresenter>(row.Children[0]);
            var badge = Assert.IsType<ContentPresenter>(row.Children[1]);

            Assert.Equal(title.DesiredSize.Width, row.DesiredSize.Width, precision: 3);
            Assert.False(badge.IsVisible);

            section.Badge = "3";
            window.UpdateLayout();
            Assert.True(badge.IsVisible);
            Assert.Equal(6d, badge.Bounds.X - title.Bounds.Right, precision: 3);

            shell.Resources["AppShell.NavigationItemSpacing"] = 18d;
            window.UpdateLayout();
            Assert.Equal(18d, badge.Bounds.X - title.Bounds.Right, precision: 3);

            section.Header = null;
            window.UpdateLayout();
            Assert.False(title.IsVisible);
            Assert.Equal(badge.DesiredSize.Width, row.DesiredSize.Width, precision: 3);
            Assert.Equal(0d, badge.Bounds.X, precision: 3);
        }
        finally
        {
            window.Close();
            application.Styles.Remove(baseTheme);
        }
    }

    [AvaloniaTheory]
    [InlineData(Key.Right, false)]
    [InlineData(Key.S, false)]
    [InlineData(Key.S, true)]
    public void ShellDeclaredInXaml_SelectsSectionThroughDefaultTheme(Key key, bool useHeaderControl)
    {
        var template = LoadDeclarativeShellTemplate();
        var application = Application.Current!;
        var baseTheme = new ShellTheme();
        application.Styles.Add(baseTheme);
        var shell = Assert.IsType<AppShell>(template.Build(null));
        if (useHeaderControl)
        {
            Assert.IsType<ShellSection>(shell.Items[1]).Header = new AccessText { Text = "_Settings" };
        }

        var window = new Window { Width = 480, Height = 400, Content = shell };
        try
        {
            window.Show();
            Assert.Null(shell.Session);
            Assert.Equal(new ShellSectionId("home"), shell.ShellNavigation.Current.Section);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Home content");
            Assert.True(Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(0)).Focus(NavigationMethod.Tab));

            if (key == Key.S)
            {
                window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
                window.KeyPress(Key.S, RawInputModifiers.Alt, PhysicalKey.S, "s");
                window.KeyRelease(Key.S, RawInputModifiers.Alt, PhysicalKey.S, "s");
                window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);
            }
            else
            {
                window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(new ShellSectionId("settings"), shell.ShellNavigation.Current.Section);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Settings content");
            var tab = Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(1));
            Assert.True(tab.IsFocused);
            var tabPeer = ControlAutomationPeer.CreatePeerForElement(tab);
            Assert.Equal("Settings", tabPeer.GetName());
            Assert.Contains(tab.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Beta");

            var selected = Assert.IsType<ShellSection>(shell.SelectedSection);
            AutomationProperties.SetName(selected, "Application settings");
            Assert.Equal("Application settings", tabPeer.GetName());
        }
        finally
        {
            window.Close();
            application.Styles.Remove(baseTheme);
        }
    }

    private static IDataTemplate LoadDeclarativeShellTemplate()
    {
        var resources = new Uri("avares://AppShell.Avalonia.Tests/Controls/DeclarativeShell.axaml");
        var declaration = new ResourceInclude(resources) { Source = resources };
        return Assert.IsAssignableFrom<IDataTemplate>(declaration.Loaded["DeclarativeShell"]);
    }
}
