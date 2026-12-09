namespace AppShell.Avalonia.Tests.Controls;

using System.Collections.ObjectModel;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;

public sealed class ActiveItemTests
{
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
        window.Styles.Add(new FluentTheme());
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
