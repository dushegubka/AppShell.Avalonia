namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::AppShell.Avalonia.SampleApp.Catalog;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.Localization;
using global::AppShell.Avalonia.SampleApp.Views.Catalog;
using global::Avalonia.Controls;
using global::Avalonia.Threading;

internal static class ExerciseRunner
{
    internal static int Run(string group, string? filter)
    {
        Strings.English = true;
        var book = new Handbook();
        var passed = 0;
        var failed = 0;
        foreach (var item in book.Recipes.OrderBy(item => RecipeFactory.Family(item.Id)))
        {
            var family = RecipeFactory.Family(item.Id);
            if (group != "All" && !string.Equals(group, family.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(filter) &&
                !string.Equals(filter, item.Id.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!item.CanRun)
            {
                Console.WriteLine($"SKIP {item.Id}: {item.PlatformMessage}");
                continue;
            }

            try
            {
                RunOne(item, book, family);
                Console.WriteLine($"PASS {family} {item.Id}");
                passed++;
            }
            catch (Exception exception)
            {
                Console.WriteLine($"FAIL {family} {item.Id}: {exception}");
                failed++;
            }
        }

        Console.WriteLine($"Actions: {passed} passed, {failed} failed");
        return failed > 0 || passed == 0 ? 1 : 0;
    }

    private static void RunOne(Recipe item, Handbook book, RecipeFamily family)
    {
        var id = item.Id;
        Action<RecipeId, DemoProbe> verify = family switch
        {
            RecipeFamily.Expert => ExpertActions.Verify,
            RecipeFamily.Navigation => NavigationActions.Verify,
            RecipeFamily.Toast => ToastActions.Verify,
            RecipeFamily.Panel => PanelActions.Verify,
            RecipeFamily.Window => WindowActions.Verify,
            RecipeFamily.Flow => FlowActions.Verify,
            RecipeFamily.Modal => ModalActions.Verify,
            RecipeFamily.Region => RegionActions.Verify,
            RecipeFamily.Menu => MenuActions.Verify,
            RecipeFamily.Life => LifeActions.Verify,
            RecipeFamily.Link => LinkActions.Verify,
            RecipeFamily.State => StateActions.Verify,
            _ => throw new ArgumentOutOfRangeException(nameof(family))
        };
        var page = new ExampleView(book, item, book.IsFeatured(id));
        var window = new Window { Width = 990, Height = 820, Content = page };
        try
        {
            window.Show();
            var ui = new DemoProbe(window, (Control)page.Demo.Content!);
            ui.Pump(80);
            verify(id, ui);
            ui.Pump();
        }
        finally
        {
            window.Content = null;
            var disposal = page.DisposeAsync().AsTask();
            SampleVerification.WaitUntil(() => disposal.IsCompleted);
            disposal.GetAwaiter().GetResult();
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
