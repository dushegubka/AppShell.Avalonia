namespace AppShell.Avalonia.Tests.Controls.ActiveItem;

using System.Collections.ObjectModel;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Controls.ActiveItem.Support;

public sealed class ActiveItemTests
{
    [AvaloniaFact]
    public void CustomNavigationButton_TracksSectionAvailabilityAndSourceMembership()
    {
        var documents = new ActiveItemViewModel("documents");
        var settings = new ActiveItemViewModel("settings");
        var items = new ObservableCollection<ActiveItemViewModel> { documents, settings };
        var shell = new AppShell
        {
            ItemsSource = items,
            SectionTemplate = new FuncDataTemplate<ActiveItemViewModel>((item, _) =>
                new ShellSection { Id = item!.Id, Content = new ContentPage() })
        };
        var button = new Button { Command = shell.SelectItemCommand, CommandParameter = settings };
        shell.Template = new FuncControlTemplate<AppShell>((_, _) => button);
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            var oldSection = Assert.Single(shell.NavigationItems, item => ReferenceEquals(item.Item, settings)).Section;
            Assert.True(button.IsEffectivelyEnabled);

            TabbedPage.SetIsTabEnabled(oldSection, false);
            Assert.False(button.IsEffectivelyEnabled);

            TabbedPage.SetIsTabEnabled(oldSection, true);
            Assert.True(button.IsEffectivelyEnabled);

            items.Remove(settings);
            Assert.False(button.IsEffectivelyEnabled);

            items.Add(settings);
            var newSection = Assert.Single(shell.NavigationItems, item => ReferenceEquals(item.Item, settings)).Section;
            Assert.NotSame(oldSection, newSection);
            Assert.True(button.IsEffectivelyEnabled);

            var notifications = 0;
            shell.SelectItemCommand.CanExecuteChanged += (_, _) => notifications++;
            TabbedPage.SetIsTabEnabled(oldSection, false);
            Assert.True(button.IsEffectivelyEnabled);
            Assert.Equal(0, notifications);

            TabbedPage.SetIsTabEnabled(newSection, false);
            Assert.False(button.IsEffectivelyEnabled);
            Assert.Equal(1, notifications);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ReplacingSectionsDuringDetach_DoesNotResubscribeTheCommand()
    {
        var first = new ShellSection { Id = "first" };
        var replacement = new ShellSection { Id = "replacement" };
        var shell = new AppShell { ItemsSource = new[] { first }, ActiveItem = first };
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new ShellTheme());
        shell.DetachedFromVisualTree += (_, _) => shell.ItemsSource = new[] { replacement };
        window.Show();
        try
        {
            window.Content = null;
            Assert.Same(replacement, Assert.Single(shell.NavigationItems).Section);
            var notifications = 0;
            shell.SelectItemCommand.CanExecuteChanged += (_, _) => notifications++;

            TabbedPage.SetIsTabEnabled(replacement, false);

            Assert.Equal(0, notifications);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task RemovingShellDuringAttach_DoesNotLeaveSectionSubscriptions()
    {
        await using var session = new AppShellSession();
        var first = new ShellSection { Id = "first" };
        var shell = new AppShell { Session = session, ItemsSource = new[] { first }, ActiveItem = first };
        var window = new Window { Width = 480, Height = 400 };
        window.Styles.Add(new ShellTheme());
        session.Navigation.Changed += (_, snapshot) =>
        {
            if (snapshot.Section == new ShellSectionId("first"))
            {
                window.Content = null;
            }
        };
        window.Show();
        try
        {
            window.Content = shell;
            Assert.Null(window.Content);
            Assert.Null(session.Navigation.Current.Section);
            var notifications = 0;
            shell.SelectItemCommand.CanExecuteChanged += (_, _) => notifications++;

            TabbedPage.SetIsTabEnabled(first, false);

            Assert.Equal(0, notifications);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeyboardSelection_SupersedesAnEarlierRequestForAnUnavailableItem(bool useAccessKey)
    {
        var first = new ShellSection { Id = "first", Header = "First" };
        var second = new ShellSection { Id = "second", Header = new AccessText { Text = "_Second" } };
        var unavailable = new ShellSection { Id = "later" };
        var items = new ObservableCollection<ShellSection> { first, second };
        var shell = new AppShell { ItemsSource = items, ActiveItem = first };
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new ShellTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        window.Show();
        try
        {
            window.UpdateLayout();
            shell.ActiveItem = unavailable;
            Assert.True(Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(0)).Focus(NavigationMethod.Tab));
            if (useAccessKey)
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
            Assert.Same(second, shell.ActiveItem);

            items.Add(unavailable);

            Assert.Same(second, shell.ActiveItem);
            Assert.Same(second, shell.SelectedSection);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SelectItemCommand_SupersedesAnEarlierRequestForAnUnavailableItem()
    {
        var first = new ShellSection { Id = "first" };
        var second = new ShellSection { Id = "second" };
        var unavailable = new ShellSection { Id = "later" };
        var items = new ObservableCollection<ShellSection> { first, second };
        var shell = new AppShell { ItemsSource = items, ActiveItem = first };

        shell.ActiveItem = unavailable;
        shell.SelectItemCommand.Execute(second);
        items.Add(unavailable);

        Assert.Same(second, shell.ActiveItem);
        Assert.Same(second, shell.SelectedSection);
    }

    [AvaloniaFact]
    public void ActiveItem_SetBeforeItemsSource_ActivatesRequestedSectionWhenAvailable()
    {
        var first = new ShellSection { Id = "first" };
        var requested = new ShellSection { Id = "requested" };
        var shell = new AppShell { ActiveItem = requested };

        shell.ItemsSource = new[] { first, requested };

        Assert.Same(requested, shell.ActiveItem);
        Assert.Same(requested, shell.SelectedSection);
    }

    [AvaloniaFact]
    public void ActiveItem_DoesNotSelectDisabledSection()
    {
        var first = new ShellSection { Id = "first" };
        var disabled = new ShellSection { Id = "disabled" };
        global::Avalonia.Controls.TabbedPage.SetIsTabEnabled(disabled, false);
        var shell = new AppShell { ItemsSource = new[] { first, disabled }, ActiveItem = first };

        shell.ActiveItem = disabled;

        Assert.Same(first, shell.ActiveItem);
        Assert.Same(first, shell.SelectedSection);
    }
}
