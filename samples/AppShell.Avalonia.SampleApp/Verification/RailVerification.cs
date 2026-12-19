namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class RailVerification
{
    private const string Missing = "The menu selector must expose both native rail modes.";
    private const string StateLost = "Expanding the rail must retain the current editor and its section.";
    private const string MissingToggle = "The side rail must have a visible toggle.";

    internal static void Run(MainWindow window)
    {
        var shell = window.ShellControl;
        var section = shell.SelectedSection!;
        var editor = section.CurrentPage!;
        var picker = ((Control)shell.Footer!).GetVisualDescendants().OfType<ComboBox>()
            .SingleOrDefault(box => box.Name == "RailMode") ?? throw new InvalidOperationException(Missing);
        SampleVerification.Require(picker is { IsEffectivelyVisible: true, ItemCount: 3 }, Missing);
        var detached = false;
        editor.DetachedFromVisualTree += OnDetached;
        try
        {
            foreach (var mode in new[] { SplitViewDisplayMode.CompactInline, SplitViewDisplayMode.CompactOverlay })
            {
                picker.SelectedIndex = mode == SplitViewDisplayMode.CompactInline ? 1 : 2;
                Layout();
                var toggle = shell.GetVisualDescendants().OfType<Button>()
                                 .SingleOrDefault(b => b.Name == "PART_RailToggle" && b.IsEffectivelyVisible)
                             ?? throw new InvalidOperationException(MissingToggle);
                var split = toggle.GetVisualAncestors().OfType<SplitView>().First();
                SampleVerification.Require(split.DisplayMode == mode && !split.IsPaneOpen, Missing);
                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Layout();
                SampleVerification.Require(shell.NavigationMenu == NavigationMenu.Rail && split.IsPaneOpen, Missing);
                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Layout();
                SampleVerification.Require(!split.IsPaneOpen, Missing);
            }

            var originalWidth = window.Width;
            picker.SelectedIndex = 1;
            window.Width = 420;
            Layout();
            SampleVerification.Require(picker.SelectedIndex == 2 &&
                                       picker.Items[1] is ComboBoxItem { IsEnabled: false }, Missing);
            window.Width = originalWidth;
            Layout();
            SampleVerification.Require(picker.Items[1] is ComboBoxItem { IsEnabled: true }, Missing);

            picker.SelectedIndex = 0;
            Layout();
            SampleVerification.Require(shell.NavigationMenu == NavigationMenu.Sidebar, Missing);
        }
        finally
        {
            editor.DetachedFromVisualTree -= OnDetached;
        }

        void OnDetached(object? sender, EventArgs args) => detached = true;

        void Layout()
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SampleVerification.Require(!detached && ReferenceEquals(section, shell.SelectedSection) &&
                                       ReferenceEquals(editor, section.CurrentPage), StateLost);
        }
    }
}
