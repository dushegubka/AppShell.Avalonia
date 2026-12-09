namespace AppShell.Avalonia.Tests.Controls;

using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using System.Collections.ObjectModel;

public sealed class ActiveItemTests
{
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
