namespace AppShell.Avalonia.SampleApp.Verification;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class CompactLayoutVerification
{
    private const string Missing = "Cannot open the sample section.";
    private const string Clipped = "The last action must be reachable in the compact viewport.";
    private const string MenuOverlap = "The alternate menu must leave room for the page on a phone.";

    private const string WrongStatus = "The status bar must describe the active template, including on a phone.";
    private const string Unnamed = "The screen reader name must include the visible button label.";

    private const string Unreachable =
        "The draft at {0} and the meeting at {1} (height {2}) must both fit the initial desktop page {3}.";

    internal static void VerifyDesktop(MainWindow window)
    {
        AppearanceVerification.VerifyCover(window);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        var open = NavigationVerification.VisibleButton(window, "Open document");
        var meeting = NavigationVerification.VisibleButton(window, "New meeting");
        var page = window.ShellControl.SelectedSection!.CurrentPage!;
        var start = open.TranslatePoint(default, page);
        var end = meeting.TranslatePoint(default, page);
        SampleVerification.Require(start is { } first && end is { } last &&
                                   last.X > first.X + open.Bounds.Width &&
                                   last.Y + meeting.Bounds.Height <= page.Bounds.Height,
            string.Format(CultureInfo.InvariantCulture, Unreachable, start, end, meeting.Bounds.Height, page.Bounds));
    }

    internal static void Run(MainWindow window)
    {
        window.Width = 320;
        window.Height = 360;
        Select(window, "settings");
        var settings = window.ShellControl.SelectedSection!.CurrentPage!;
        VerifyReachable(settings.GetVisualDescendants().OfType<CheckBox>().Last(), settings);

        Select(window, "documents");
        var documents = window.ShellControl.SelectedSection!.CurrentPage!;
        var open = NavigationVerification.VisibleButton(window, "Open document");
        var lastAction = NavigationVerification.VisibleButton(window, "Adaptive delivery");
        SampleVerification.Require(open.Focus(NavigationMethod.Tab), Clipped);
        for (var i = 0; i < 32 && !lastAction.IsFocused; i++)
        {
            window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            Dispatcher.UIThread.RunJobs();
        }

        SampleVerification.Require(lastAction.IsFocused, Clipped);
        VerifyReachable(lastAction, documents);

        var alternate = NavigationVerification.VisibleButton(window, "Template");
        OverlaysVerification.Activate(alternate);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        SampleVerification.Require(documents.Bounds.Width >= window.ShellControl.Bounds.Width * 0.9 &&
                                   documents.Bounds.Height > 0, MenuOverlap);
        var status = (Control)window.ShellControl.Footer!;
        SampleVerification.Require(status.GetVisualDescendants().OfType<TextBlock>()
            .Any(text => text.IsEffectivelyVisible && text.Text == "Template"), WrongStatus);
        var name = ControlAutomationPeer.CreatePeerForElement(alternate).GetName();
        SampleVerification.Require(name.Contains("Template", StringComparison.Ordinal), Unnamed);
        OverlaysVerification.Activate(alternate);
    }

    private static void Select(MainWindow window, string section)
    {
        var selection = window.Session.Navigation.SelectSectionAsync(new ShellSectionId(section));
        SampleVerification.Require(SampleVerification.Complete(selection) == NavigationResult.Completed, Missing);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static void VerifyReachable(Control action, Control page)
    {
        SampleVerification.Require(action.Focus(NavigationMethod.Tab), Clipped);
        Dispatcher.UIThread.RunJobs();
        page.UpdateLayout();
        var topLeft = action.TranslatePoint(default, page);
        SampleVerification.Require(action.IsEffectivelyVisible && action.Bounds.Height > 0 &&
                                   topLeft is { } p && p.Y >= -1 &&
                                   p.Y + action.Bounds.Height <= page.Bounds.Height + 1, Clipped);
    }
}
