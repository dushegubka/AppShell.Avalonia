using AppShell.Avalonia.SampleApp.Catalog;
using AppShell.Avalonia.SampleApp.Examples;
using AppShell.Avalonia.SampleApp.Views.Catalog;
using Avalonia.Controls;
using Avalonia;
using Avalonia.Threading;
using Avalonia.Interactivity;
using Avalonia.Headless;
using Avalonia.Input;
using AppShell.Avalonia.SampleApp.Localization;
using Avalonia.VisualTree;

namespace AppShell.Avalonia.SampleApp.Verification;

internal static class CatalogVerification
{
    private const string Failure = "Sample catalog verification failed.";
    private const string Complete = "Catalog verified at desktop and mobile widths.";

    internal static void Run()
    {
        foreach (var english in new[] { false, true })
        {
            Strings.English = english;
            VerifyLanguage();
            PlaygroundVerification.Run();
            ShowcaseVerification.Run();
        }
    }

    private static void VerifyLanguage()
    {
        var book = new Handbook();
        SampleVerification.Require(book.Recipes.Count == 130 &&
                                   book.Recipes.Count(item => item.Level == 4) == 15 &&
                                   book.Search(book.Recipes, "CanLeaveCommand")
                                       .Any(item => item.Id == RecipeId.Guard) &&
                                   book.Search(book.Recipes, "черновик").Any(item => item.Id == RecipeId.Guard) &&
                                   book.Search(book.Recipes, "BottomSheet").Any() &&
                                   book.Recipes.All(item => item.Title.Length > 0 && item.EnglishTitle.Length > 0 &&
                                                            (item.Code.Length > 0 || item.Xaml.Length > 0)), Failure);

        var recipe = book.Recipes.First();
        book.Remember(recipe);
        book.Remember(recipe);
        SampleVerification.Require(book.Recent.Count == 1 && book.Toggle(recipe.Id) &&
                                   book.Favorites.Single() == recipe && !book.Toggle(recipe.Id), Failure);

        var window = new Window { Width = 1280, Height = 820 };
        window.Show();
        try
        {
            var catalog = new CatalogView();
            window.Content = catalog;
            Layout(window);
            var overflow = catalog.Shell.GetVisualDescendants().OfType<Button>()
                .First(button => button.Name == "PART_OverflowButton");
            SampleVerification.Require(overflow.ContentTemplate is not null &&
                                       Equals(overflow.Content, Strings.Pick("Ещё", "More")), Failure);

            VerifyRapidSelection(catalog, window, book);
            VerifyDiscovery(catalog, window, book);
            foreach (var section in new[]
                     {
                         catalog.Playground, catalog.Showcase, catalog.Gallery, catalog.Recipes, catalog.Favorites,
                         catalog.Overview
                     })
            {
                catalog.Shell.SelectedItem = section;
                Layout(window);
                SampleVerification.Require(ReferenceEquals(catalog.Shell.SelectedItem, section), Failure);
            }

            window.Content = null;
            Dispose(catalog);
            foreach (var item in book.Recipes)
            {
                Console.WriteLine(item.Id);
                var view = new ExampleView(book, item, book.IsFeatured(item.Id));
                window.Content = view;
                if (!item.CanRun)
                {
                    Layout(window);
                    SampleVerification.Require(!view.FirstTab.IsEnabled && view.Demo.Content is null &&
                                               view.Details.IsVisible && !view.OpenDemo.IsVisible, Failure);
                    window.Content = null;
                    Dispose(view);
                    continue;
                }

                Layout(window, view);
                foreach (var tab in new[] { view.SecondTab, view.ThirdTab, view.FirstTab })
                {
                    if (tab.IsEnabled)
                    {
                        tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                }

                SampleVerification.Require(view.Frame.IsVisible, Failure);
                window.Content = null;
                Dispose(view);
                Dispatcher.UIThread.RunJobs();
            }

            Console.WriteLine(Complete);
        }
        finally
        {
            window.Close();
        }
    }

    private static void VerifyRapidSelection(CatalogView catalog, Window window, Handbook book)
    {
        var shell = catalog.Shell;
        var probe = new Actions.DemoProbe(window, catalog);
        window.Width = 1280;
        probe.Pump();
        shell.SelectedItem = catalog.Gallery;
        shell.SelectedItem = catalog.Recipes;
        probe.Pump();
        probe.Expect(catalog.GalleryHost.Children.Count == 0 && catalog.RecipesHost.Children.Count == 1,
            "The catalog built a page that was superseded before the next frame");

        RecipeCard? firstCard = null;
        foreach (var index in new[] { 3, 1, 2, 1, 0, 4, 3, 4, 5, 0, 1, 2, 0 })
        {
            var tab = (TabItem)shell.ContainerFromIndex(index)!;
            var point = tab.TranslatePoint(new Point(tab.Bounds.Width / 2, tab.Bounds.Height / 2), window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            window.UpdateLayout();
            probe.Expect(shell.SelectedIndex == index && tab.IsSelected &&
                         ReferenceEquals(shell.SelectedSection, shell.Items[index]),
                $"Sidebar selection diverged at {index}, selected {shell.SelectedIndex}");
            if (shell.SelectedSection == catalog.Gallery)
            {
                probe.Pump();
                var card = catalog.GalleryHost.GetVisualDescendants().OfType<RecipeCard>().First();
                probe.Expect(probe.All<RecipeCard>().Count() < book.Gallery.Count(),
                    "The sidebar realized the entire gallery before showing the first screen");
                firstCard ??= card;
                probe.Expect(ReferenceEquals(card, firstCard), "Switching sections rebuilt the unchanged gallery");
            }
        }

        probe.Pump();
        probe.Expect(catalog.OverviewHost.IsAttachedToVisualTree() && catalog.OverviewHost.IsEffectivelyVisible &&
                     catalog.OverviewHost.Bounds.Width > 0, "The last selected page is missing");
    }

    private static void VerifyDiscovery(CatalogView catalog, Window window, Handbook book)
    {
        const string Missing = "Every topic and difficulty must lead to a usable example.";
        SampleVerification.Require(book.Recipes.All(r => r.Level is >= 1 and <= 4 &&
                                                         r.RussianHint.Length > 0 && r.EnglishHint.Length > 0),
            Missing);
        window.Width = 1280;
        catalog.Shell.SelectedItem = catalog.Recipes;
        var probe = new Actions.DemoProbe(window, catalog);
        probe.Pump();
        probe.Expect(!probe.All<ExampleView>().Any(), Missing);
        var advanced = Strings.Pick("Сложные", "Advanced");
        var all = Strings.Pick("Все", "All");
        var drawers = book.Recipes.Single(item => item.Id == RecipeId.FourEdges).Group;
        var advancedCount = book.Recipes.Count(item => item.Level == 3);
        probe.Expect(advancedCount == 20, "Unexpected number of advanced recipes.");
        foreach (var width in new[] { 1280, 360 })
        {
            window.Width = width;
            catalog.Shell.SelectedItem = catalog.Gallery;
            probe.Pump();
            CheckLevels("Gallery");
            catalog.Shell.SelectedItem = catalog.Recipes;
            probe.Pump();
            probe.Click(drawers);
            CheckLevels("Drawers");
            probe.Click(Strings.Pick("‹ Темы", "‹ Topics"));
        }

        window.Width = 1280;
        probe.Pump();
        probe.Expect(book.Search(book.Recipes, "сложные").Count() == advancedCount &&
                     book.Search(book.Recipes, "advanced").Count() == advancedCount &&
                     book.Search(book.Recipes, "эксперт").Count() == 15 &&
                     book.Search(book.Gallery, "Expert").Count() == 15, "Level search did not return every match.");

        void CheckResults(int level, int expected, string context)
        {
            var results = probe.All<RecipeShelf>().Single().GetVisualDescendants()
                .OfType<ItemsControl>().Single(control => control.ItemsSource is Recipe[][]);
            var items = results.Items.Cast<Recipe[]>().SelectMany(row => row).ToArray();
            probe.Expect(items.Length == expected && items.All(recipe => recipe.Level == level) &&
                         items.Distinct().Count() == expected, $"{context}: incomplete results");
            for (var index = 0; index < results.ItemCount; index++)
            {
                results.ScrollIntoView(index);
                var row = (Recipe[])results.Items[index]!;
                probe.Wait(() => row.All(recipe => probe.Has(recipe.Title)), $"{context}: missing row {index}");
            }

            results.ScrollIntoView(0);
            probe.Pump();
        }

        void CheckLevels(string context)
        {
            probe.Click(advanced);
            CheckResults(3, advancedCount, context);
            probe.Click("Expert");
            CheckResults(4, 15, context);
            probe.Click(all);
        }

        var topics = book.Recipes.Select(r => r.Group).Distinct().ToArray();
        probe.Expect(topics.Length == 15 && topics.All(probe.Has), Missing);
        var desktop = book.Recipes.Where(r => r.DesktopOnly).Select(r => r.Id).Order();
        probe.Expect(
            desktop.SequenceEqual(new[] { RecipeId.DetachDocument, RecipeId.CloseReview, RecipeId.UnifiedWorkspace }),
            "The set of Windows-only examples changed.");
        probe.Click("Expert");
        CheckResults(4, 15, "Expert");
        var ide = book.Recipes.Single(r => r.Id == RecipeId.WorkspaceIde);
        probe.Click(ide.Title);
        probe.Wait(() => probe.Has(ide.Hint), Missing);
        var ideView = probe.All<ExampleView>().Single();
        probe.Click(ideView.ReturnButton);
        CheckResults(4, 15, "Back from example");
        probe.Click(Strings.Pick("Все", "All"));
        probe.Wait(() => probe.All<TopicCard>().Count() == 15, Missing);
        var target = book.Recipes.First(r => r.Id == RecipeId.Guard);
        probe.Click(target.Group);
        probe.Wait(() => probe.Has(target.Title), Missing);
        probe.Click(target.Title);
        probe.Wait(() => probe.Has(target.Hint), Missing);
        var example = probe.All<ExampleView>().Single();
        probe.Click(example.ExpandButton);
        probe.Wait(() => !catalog.Shell.IsNavigationEffectivelyVisible, Missing);
        probe.Click(example.CollapseButton);
        probe.Wait(() => catalog.Shell.IsNavigationEffectivelyVisible, Missing);
        probe.Click(example.ReturnButton);
        probe.Wait(() => !probe.All<ExampleView>().Any() && probe.Has(target.Title), Missing);
    }

    private static void Dispose(IAsyncDisposable page)
    {
        var pending = page.DisposeAsync().AsTask();
        SampleVerification.WaitUntil(() => pending.IsCompleted, Failure);
        pending.GetAwaiter().GetResult();
    }

    private static void Layout(Window window, ExampleView? view = null)
    {
        foreach (var width in new[] { 1280, 360 })
        {
            window.Width = width;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            if (view is null)
            {
                continue;
            }

            var root = (Control)view.Demo.Content!;
            var area = new Rect(window.ClientSize);

            bool Drawn(Control item) => item.IsEffectivelyVisible && item.Bounds.Width > 0 && item.Bounds.Height > 0 &&
                                        item.TranslatePoint(default, window) is { } origin &&
                                        new Rect(origin, item.Bounds.Size).Intersects(area);

            bool HasContent() => root.GetVisualDescendants().OfType<Control>().Any(item =>
                item is TextBlock { Text.Length: > 0 } or TextBox or Button && Drawn(item));

            SampleVerification.WaitUntil(() => Drawn(root) && HasContent(),
                $"Missing or empty demo at {width} DIP: {view.Caption.Text}");

            foreach (var shell in root.GetVisualDescendants().OfType<global::AppShell.Avalonia.Controls.AppShell>()
                         .Where(Drawn))
            {
                if (shell.SelectedSection?.CurrentPage is { } current)
                {
                    SampleVerification.WaitUntil(() =>
                            current.IsAttachedToVisualTree() && current.IsEffectivelyVisible &&
                            current.Bounds.Width > 0 && current.Bounds.Height > 0,
                        $"Selected page missing at {width} DIP: {view.Caption.Text}");
                }
            }
        }
    }
}
