using AppShell.Avalonia.Controls;
using AppShell.Avalonia.Controls.Sections;
using AppShell.Avalonia.SampleApp.Views.Playground;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static AppShell.Avalonia.SampleApp.Localization.Strings;
using static AppShell.Avalonia.SampleApp.Verification.SampleVerification;
using Shell = AppShell.Avalonia.Controls.AppShell;

namespace AppShell.Avalonia.SampleApp.Verification;

internal static class PlaygroundVerification
{
    internal static void Run()
    {
        var page = new PlaygroundView();
        var window = new Window { Width = 1280, Height = 820, Content = page };
        window.Show();
        try
        {
            Layout(window);
            var shell = Find<Shell>(page).Single();
            var editor = Find<LayoutEditor>(page).Single();
            var output = Find<TextBox>(page).Single(box => box.IsReadOnly);
            var menu = Find<ComboBox>(editor).First();
            Require(shell.NavigationMenu == NavigationMenu.Rail && shell.Width == 960,
                "Default preview is not a rail.");
            WaitUntil(() => Contains(shell, Pick("План релиза", "Release plan")), "Initial rail has no documents.");
            foreach (var mode in Enum.GetValues<NavigationMenu>())
            {
                menu.SelectedItem = mode;
                Layout(window);
                Require(shell.NavigationMenu == mode && output.Text!.Contains($"Menu=\"{mode}\""),
                    $"Preview or XAML ignored {mode}.");
                WaitUntil(() => Find<NotesView>(shell).Any(view => view.Bounds.Width > 0 && view.Bounds.Height > 0),
                    $"Notes are missing with {mode}.");
            }

            menu.SelectedItem = NavigationMenu.Rail;
            var threshold = Find<NumericUpDown>(editor).First();
            Require(!threshold.ShowButtonSpinner && threshold.Bounds.Width > 60, "Hidden breakpoint value.");
            threshold.Value = 980;
            Layout(window);
            Require(shell.NavigationMenu == NavigationMenu.Bar && output.Text!.Contains("MinWidth=\"980\""),
                "Moving a breakpoint did not activate the narrower layout.");
            Click(window, Pick("＋  Порог", "＋  Breakpoint"));
            Require(shell.NavigationLayouts.Count == 4 && shell.NavigationLayouts[1].MinWidth == 960,
                "Adding a breakpoint failed.");
            Click(window, "C#");
            Require(output.Text!.Contains("MinWidth = 960") && output.Text.Contains("MinWidth = 980"),
                "C# output does not match the preview.");
            Click(window, "×");
            Require(shell.NavigationLayouts.Count == 3 && !output.Text!.Contains("MinWidth = 960"),
                "Removing a breakpoint failed.");
            Click(window, Pick("Сбросить", "Reset"));
            var notes = Find<NotesView>(shell).Single();
            var note = Find<Button>(notes).First(button => button.Content is Grid);
            note.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Layout(window);
            var fields = Find<TextBox>(notes).ToArray();
            fields[0].Text = "Preview test";
            fields[1].Text = "Edited body";
            Click(window, Pick("Сохранить", "Save"));
            Require(notes.Count == 3 && Contains(notes, "Preview test") && Contains(notes, "Edited body"),
                "Editing the note did not update its contents.");
            Click(window, Pick("События", "Events"));
            Require(output.Text!.Contains("Preview test"), "No edit event.");
            foreach (var section in shell.Items.OfType<ShellSection>())
            {
                shell.SelectedItem = section;
                Layout(window);
                WaitUntil(() => shell.SelectedItem == section &&
                                section.Content is ContentPage { Content: Control body } &&
                                body.IsAttachedToVisualTree() && Contains(body, section.Header!.ToString()!),
                    $"Empty section {section.Id}.");
            }

            shell.SelectedIndex = 1;
            WaitUntil(() => Contains(shell, Pick("Папки", "Folders")), "Folders did not open.");
            Click(window, $"{notes.Folders[0]}   ·   1");
            WaitUntil(() => Contains(shell, "Preview test") && !Contains(shell, Pick("Архитектура", "Architecture")),
                "Folder filter did not hide unrelated notes.");
            Click(window, Pick("Все заметки", "All notes"));
            Require(Contains(shell, Pick("Архитектура", "Architecture")), "All notes did not restore the notebook.");
            Click(window, Pick("＋  Создать", "＋  New"));
            var create = Find<TextBox>(notes).ToArray();
            create[0].Text = "Second draft";
            create[1].Text = "Create flow";
            Layout(window);
            Click(window, Pick("Сохранить", "Save"));
            Require(notes.Count == 4 && Contains(notes, "Second draft"), "Creating the note failed.");

            shell.SelectedIndex = 3;
            WaitUntil(
                () => Find<CheckBox>(shell).Any(box => Equals(box.Content, Pick("Показывать даты", "Show dates"))),
                "Missing notebook settings.");
            var showDates = Find<CheckBox>(shell)
                .First(box => Equals(box.Content, Pick("Показывать даты", "Show dates")));
            showDates.IsChecked = false;
            shell.SelectedIndex = 0;
            WaitUntil(() => Contains(shell, "Second draft") && !Contains(shell, "16.01.2025"),
                "Appearance changes did not reach the notebook.");
            window.Width = 360;
            Layout(window);
            Click(window, Pick("Меню", "Menu"));
            Require(editor.IsEffectivelyVisible, "Mobile settings did not open.");
            Click(window, Pick("Готово", "Done"));
            Require(!editor.IsEffectivelyVisible, "Mobile settings did not close.");
        }
        finally
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static IEnumerable<T> Find<T>(Control root) where T : Control =>
        root.GetVisualDescendants().OfType<T>().Where(item => item.IsEffectivelyVisible);

    private static bool Contains(Control root, string value) =>
        Find<TextBlock>(root).Any(block => block.Text == value && block.Bounds.Width > 0);

    private static void Click(Window window, string label)
    {
        var button = Find<Button>(window).First(button => Equals(button.Content, label));
        Require(button.IsEffectivelyEnabled, $"Disabled action: {label}.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Layout(window);
    }

    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
