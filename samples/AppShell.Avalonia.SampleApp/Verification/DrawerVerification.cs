namespace AppShell.Avalonia.SampleApp.Verification;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class DrawerVerification
{
    private const string Missing = "The sample must expose a working panel on each of the four edges.";

    private const string Hidden =
        "The {0} drawer button at {1} with size {2} must fit inside the {3} header.";

    private const string Overlap =
        "Only the notes drawer may reserve space along the sides while search overlays the page.";

    private const string Draft = "Unsent note";
    private const string NotesOverlayError = "Overlay notes must shade the shell without moving the page or sides.";
    private const string NotesSplitError = "Push content must reserve the height of notes and remove the scrim.";
    private const string NotesDraftError = "The open note must survive layout changes.";

    private const string NotesSizeError =
        "Expected centered bottom notes of width {0} in a {1} DIP host, found {2}.";

    private const string DismissFailure = "Back must dismiss the last opened drawer and keep the open document.";

    internal static void Run(MainWindow window)
    {
        var shell = window.ShellControl;
        var page = shell.SelectedSection!.CurrentPage;
        var originalSize = window.ClientSize;
        var edges = new[] { DrawerPlacement.Left, DrawerPlacement.Right, DrawerPlacement.Bottom, DrawerPlacement.Top };
        foreach (var (width, height) in new[]
                     { (320, 360), (360, 740), (420, 755), (719, 680), (720, 680), (1240, 760) })
        {
            window.Width = width;
            window.Height = height;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SampleVerification.Require(shell.Drawers.Count == edges.Length &&
                                       shell.Drawers.Select(d => d.DrawerPlacement).Distinct().Count() == edges.Length,
                Missing);
            var active = new Stack<(DrawerPage Panel, ToggleButton Toggle)>();
            foreach (var edge in edges)
            {
                var toggle = FindToggle(window, edge);
                var drawer = shell.Drawers.Single(d => d.DrawerPlacement == edge);
                if (edge == DrawerPlacement.Top)
                {
                    SearchDrawerVerification.Open(window, toggle, drawer);
                }
                else if (edge == DrawerPlacement.Bottom)
                {
                    OpenNotes(window, toggle, drawer);
                }
                else
                {
                    OverlaysVerification.Activate(toggle);
                }

                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                active.Push((drawer, toggle));
                SampleVerification.Require(toggle.IsChecked == true && drawer.IsOpen &&
                                           shell.Drawers.Count(d => d.IsOpen) == active.Count, Missing);
            }

            var search = shell.Drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Top);
            var notes = shell.Drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Bottom);
            var pane = notes.GetVisualDescendants().OfType<Panel>().Single(panel => panel.Name == "PART_PaneRoot");
            var expectedWidth = shell.Bounds.Width >= 720 ? 640 : shell.Bounds.Width;
            SampleVerification.Require(Math.Abs(pane.Bounds.Width - expectedWidth) < 1 &&
                                       Math.Abs(pane.Bounds.Center.X - notes.Bounds.Width / 2) < 1,
                string.Format(CultureInfo.InvariantCulture, NotesSizeError, expectedWidth, notes.Bounds.Width,
                    pane.Bounds));

            foreach (var side in shell.Drawers.Where(d =>
                         d.DrawerPlacement is DrawerPlacement.Left or DrawerPlacement.Right))
            {
                var origin = side.TranslatePoint(default, search);
                SampleVerification.Require(origin is { } point && point.Y == 0 &&
                                           side.Bounds.Height >= 60 &&
                                           point.Y + side.Bounds.Height <= search.Bounds.Height - notes.DrawerLength,
                    Overlap);
            }

            var left = shell.Drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Left);
            var right = shell.Drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Right);
            if (width <= 420)
            {
                SampleVerification.Require(Math.Abs(left.DrawerLength + right.DrawerLength - shell.Bounds.Width) < 1,
                    Overlap);
            }

            while (active.TryPop(out var entry))
            {
                if (entry.Panel == notes)
                {
                    ToggleNotesMode(window, notes);
                    SampleVerification.Require(notes.DisplayMode == SplitViewDisplayMode.Overlay &&
                                               notes.BackdropBrush is not null, NotesOverlayError);
                }

                var result = SampleVerification.Complete(window.Session.Navigation.GoBackAsync());
                Dispatcher.UIThread.RunJobs();
                SampleVerification.Require(result == NavigationResult.Completed && !entry.Panel.IsOpen &&
                                           entry.Toggle.IsChecked == false &&
                                           shell.Drawers.Count(d => d.IsOpen) == active.Count &&
                                           ReferenceEquals(page, shell.SelectedSection.CurrentPage), DismissFailure);
            }
        }

        window.Width = originalSize.Width;
        window.Height = originalSize.Height;
        window.UpdateLayout();
    }

    private static void OpenNotes(MainWindow window, ToggleButton toggle, DrawerPage notes)
    {
        var shell = window.ShellControl;
        var section = shell.SelectedSection!;
        var left = shell.Drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Left);
        var right = shell.Drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Right);
        var content = section.Bounds;
        var shortcuts = left.Bounds;
        var inspector = right.Bounds;

        OverlaysVerification.Activate(toggle);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        SampleVerification.Require(notes.IsOpen && notes.DisplayMode == SplitViewDisplayMode.Overlay &&
                                   notes.BackdropBrush is not null && section.Bounds == content &&
                                   left.Bounds == shortcuts && right.Bounds == inspector, NotesOverlayError);

        var field = notes.GetVisualDescendants().OfType<TextBox>().Single();
        field.Text = Draft;
        ToggleNotesMode(window, notes);
        SampleVerification.Require(notes.IsOpen && notes.DisplayMode == SplitViewDisplayMode.Inline &&
                                   notes.BackdropBrush is null &&
                                   Math.Abs(section.Bounds.Height + notes.DrawerLength - content.Height) < 1 &&
                                   Math.Abs(left.Bounds.Height + notes.DrawerLength - shortcuts.Height) < 1 &&
                                   Math.Abs(right.Bounds.Height + notes.DrawerLength - inspector.Height) < 1,
            NotesSplitError);
    }

    private static void ToggleNotesMode(MainWindow window, DrawerPage notes)
    {
        var push = notes.GetVisualDescendants().OfType<CheckBox>().Single();
        SampleVerification.Require(push.IsEffectivelyVisible && push.Bounds.Width > 0 && push.Bounds.Height > 0,
            NotesSplitError);
        OverlaysVerification.Activate(push);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        SampleVerification.Require(
            notes.IsOpen && notes.GetVisualDescendants().OfType<TextBox>().Single().Text == Draft,
            NotesDraftError);
    }

    internal static ToggleButton FindToggle(MainWindow window, DrawerPlacement edge)
    {
        var header = (Control)window.ShellControl.Header!;
        var button = header.GetVisualDescendants().OfType<ToggleButton>()
            .SingleOrDefault(item => item.Tag is DrawerPlacement placement && placement == edge);
        if (button is not { IsEffectivelyVisible: true, IsEnabled: true } ||
            button.TranslatePoint(default, header) is not { } origin ||
            button.Bounds.Width <= 0 || button.Bounds.Height <= 0 || origin.X < 0 || origin.Y < 0 ||
            origin.X + button.Bounds.Width > header.Bounds.Width + 1 ||
            origin.Y + button.Bounds.Height > header.Bounds.Height + 1)
        {
            throw new InvalidOperationException(string.Format(Hidden, edge, button?.TranslatePoint(default, header),
                button?.Bounds.Size, header.Bounds.Size));
        }

        return button;
    }
}
