using AppShell.Avalonia.SampleApp.Catalog;
using AppShell.Avalonia.SampleApp.Examples;
using AppShell.Avalonia.SampleApp.Views.Catalog;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Interactivity;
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
        }
    }

    private static void VerifyLanguage()
    {
        var book = new Handbook();
        SampleVerification.Require(book.Recipes.Count == 115 &&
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

            foreach (var section in new[]
                     {
                         catalog.Playground, catalog.Showcase, catalog.Gallery, catalog.Recipes, catalog.Favorites,
                         catalog.Overview
                     })
            {
                catalog.Shell.SelectedItem = section;
                Layout(window);
                SampleVerification.Require(catalog.Shell.SelectedItem == section, Failure);
            }

            window.Content = null;
            Dispose(catalog);
            foreach (var item in book.Recipes)
            {
                Console.WriteLine(item.Id);
                var view = new ExampleView(book, item, book.IsFeatured(item.Id));
                window.Content = view;
                Layout(window);
                SampleVerification.Require(view.Bounds.Width > 0, Failure);
                SampleVerification.Require(view.Demo.Content is Control demo && demo.IsAttachedToVisualTree(), Failure);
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

    private static void Dispose(IAsyncDisposable page)
    {
        var pending = page.DisposeAsync().AsTask();
        SampleVerification.WaitUntil(() => pending.IsCompleted, Failure);
        pending.GetAwaiter().GetResult();
    }

    private static void Layout(Window window)
    {
        foreach (var width in new[] { 1280, 360 })
        {
            window.Width = width;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
