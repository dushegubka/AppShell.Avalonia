namespace AppShell.Avalonia.Tests.Controls.SectionSource;

using System.Collections.ObjectModel;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.SectionSource.Support;

public sealed class SectionSourceTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void SelectingEqualViewModels_UsesTheRequestedInstance(bool useCommand)
    {
        var first = new SectionSourceViewModel("Settings");
        var second = new SectionSourceViewModel("Settings");
        var shell = new AppShell
        {
            ItemsSource = new[] { first, second },
            SectionTemplate = new FuncDataTemplate<SectionSourceViewModel>((item, _) =>
                new ShellSection { Id = ReferenceEquals(item, first) ? "first" : "second" }),
            ActiveItem = first
        };

        if (useCommand)
        {
            shell.SelectItemCommand.Execute(second);
        }
        else
        {
            shell.ActiveItem = second;
        }

        Assert.Equal(1, shell.SelectedIndex);
        Assert.Same(second, shell.ActiveItem);
        Assert.Equal("second", shell.SelectedSection?.Id);
    }

    [AvaloniaFact]
    public async Task RemovingGuardedViewModel_DoesNotTreatAnEqualRetainedViewModelAsTheSameSection()
    {
        var original = new SectionSourceViewModel("Settings");
        var replacement = new SectionSourceViewModel("Settings");
        var requested = new SectionSourceViewModel("Requested");
        var identifiers = new Dictionary<SectionSourceViewModel, string>(ReferenceEqualityComparer.Instance)
        {
            [original] = "original",
            [replacement] = "replacement",
            [requested] = "requested"
        };
        var shell = new AppShell
        {
            ItemsSource = new[] { original },
            SectionTemplate = new FuncDataTemplate<SectionSourceViewModel>((item, _) => new ShellSection
            {
                Id = identifiers[item!],
                Content = new ContentPage(),
                PageTransition = null
            }),
            ActiveItem = original
        };
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new ShellTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        window.Show();
        try
        {
            var guardCalls = 0;
            var request = new ShellPageRequest(_ => ValueTask.FromResult(
                new ShellPageContent(new TextBox(), CanLeaveAsync: _ =>
                {
                    guardCalls++;
                    return ValueTask.FromResult(false);
                })));
            Assert.Equal(NavigationResult.Completed, await shell.ShellNavigation.PushAsync(request));
            shell.ActiveItem = requested;

            shell.ItemsSource = new[] { replacement, requested };
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            Assert.Equal(0, guardCalls);
            Assert.Same(requested, shell.ActiveItem);
            Assert.Equal("requested", shell.SelectedSection?.Id);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ReplacingSource_AppliesPendingItemWithoutPublishingFallback()
    {
        var first = new ShellSection { Id = "first" };
        var fallback = new ShellSection { Id = "fallback" };
        var requested = new ShellSection { Id = "requested" };
        var shell = new AppShell { ItemsSource = new[] { first }, ActiveItem = first };
        shell.ActiveItem = requested;
        var published = new List<object?>();
        shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShell.ActiveItemProperty)
            {
                published.Add(change.NewValue);
            }
        };

        shell.ItemsSource = new[] { fallback, requested };

        Assert.Same(requested, shell.ActiveItem);
        Assert.Same(requested, Assert.Single(published));
    }

    [AvaloniaFact]
    public void ReplacingSource_HonorsSelectionRequestedWhenNavigationItemsChange()
    {
        var first = new ShellSection { Id = "first" };
        var last = new ShellSection { Id = "last" };
        var inserted = new ShellSection { Id = "inserted" };
        var shell = new AppShell { ItemsSource = new[] { first, last }, ActiveItem = first };
        shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShell.NavigationItemsProperty)
            {
                shell.SelectedIndex = 2;
            }
        };

        shell.ItemsSource = new[] { first, inserted, last };

        Assert.Same(last, shell.ActiveItem);
        Assert.Same(last, shell.SelectedSection);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task ReorderingRetainedItems_PreservesSelectionAndOpenEditor(bool replaceSource, bool equalViewModels)
    {
        var documents = new SectionSourceViewModel("Documents");
        var settings = new SectionSourceViewModel("Settings");
        var help = new SectionSourceViewModel(equalViewModels ? "Settings" : "Help");
        var sectionIds = new Dictionary<SectionSourceViewModel, string>(ReferenceEqualityComparer.Instance)
        {
            [documents] = "documents",
            [settings] = "settings",
            [help] = "help"
        };
        var items = new ObservableCollection<SectionSourceViewModel> { documents, settings, help };
        var shell = new AppShell
        {
            ItemsSource = items,
            SectionTemplate = new FuncDataTemplate<SectionSourceViewModel>((item, _) => new ShellSection
            {
                Id = sectionIds[item!],
                Header = item!.Title,
                Content = new ContentPage(),
                PageTransition = null
            }),
            ActiveItem = settings
        };
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new ShellTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        window.Show();
        try
        {
            var section = Assert.IsType<ShellSection>(shell.SelectedSection);
            Assert.Equal(new ShellSectionId("settings"), shell.ShellNavigation.Current.Section);
            var editor = new TextBox { Text = "Unsaved draft" };
            Assert.Equal(NavigationResult.Completed,
                await shell.ShellNavigation.PushAsync(new ShellPageRequest(editor)));
            var initialStack = section.NavigationStack.ToArray();
            Assert.Equal(2, initialStack.Length);

            var selectionChanges = new List<AvaloniaProperty>();
            shell.PropertyChanged += (_, change) =>
            {
                if (change.Property == AppShell.ActiveItemProperty ||
                    change.Property == AppShell.SelectedSectionProperty)
                {
                    selectionChanges.Add(change.Property);
                }
            };

            if (replaceSource)
            {
                shell.ItemsSource = new ObservableCollection<SectionSourceViewModel> { documents, help, settings };
            }
            else
            {
                items.Move(1, 2);
            }

            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            Assert.Equal(2, shell.SelectedIndex);
            Assert.Same(settings, shell.ActiveItem);
            Assert.Same(section, shell.SelectedSection);
            Assert.Equal(initialStack, section.NavigationStack);
            Assert.Same(editor, shell.ShellNavigation.Current.CurrentContent);
            Assert.Contains(editor, window.GetVisualDescendants().OfType<TextBox>());
            Assert.True(editor.IsEffectivelyVisible);
            Assert.Equal("Unsaved draft", editor.Text);
            Assert.Empty(selectionChanges);
        }
        finally
        {
            window.Close();
        }
    }
}
