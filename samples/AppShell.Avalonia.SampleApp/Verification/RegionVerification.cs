namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.SampleApp.ViewModels.Mail;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class RegionVerification
{
    private const string EmptyStateError = "The empty reader hint must be visible only with no open message.";
    private const string ForwardError = "Forward must reopen the last message exactly once.";
    private const string MissingInbox = "Missing the inbox region sample.";

    private const string UnexpectedStack =
        "Opening the next message must replace the attachment and the previous message.";

    private const string UnexpectedPanes = "Resizing should change the number of visible message previews only.";
    private const string PendingSelectionError = "Only the latest selection should wait for the reader.";

    internal static void Run(MainWindow window)
    {
        var shell = window.ShellControl;
        var section = shell.Items.OfType<ShellSection>().FirstOrDefault(item =>
            item.Content is Control { Name: "RegionInbox" }) ?? throw new InvalidOperationException(MissingInbox);
        shell.SelectedItem = section;
        window.Width = 1080;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        var controls = section.GetVisualDescendants().OfType<Control>().ToArray();
        var host = controls.OfType<NavigationPage>().Single(item => AppShell.GetRegion(item) is not null);
        var history = controls.OfType<ItemsControl>().Single(item => RegionHistory.GetSource(item) is not null);
        var hint = controls.Single(item => item.Name == "EmptyReader");
        SampleVerification.Require(hint.IsVisible && !host.IsVisible, EmptyStateError);
        var first = controls.OfType<Button>().Single(item => item.Name == "FirstMessage");
        var second = controls.OfType<Button>().Single(item => item.Name == "SecondMessage");
        OverlaysVerification.Activate(first);
        SampleVerification.WaitUntil(() => host.StackDepth == 1, UnexpectedStack);
        SampleVerification.Require(!hint.IsVisible && host.IsVisible, EmptyStateError);
        var message = host.CurrentPage;
        window.UpdateLayout();
        var attachment = host.GetVisualDescendants().OfType<Button>().Single(item => item.Name == "OpenAttachment");
        OverlaysVerification.Activate(attachment);
        SampleVerification.WaitUntil(() => host.StackDepth == 2 && history.ItemCount == 1, UnexpectedPanes);
        window.Width = 380;
        window.UpdateLayout();
        SampleVerification.WaitUntil(() => history.ItemCount == 0 && host.StackDepth == 2, UnexpectedPanes);
        SampleVerification.Require(!first.IsEffectivelyVisible && host.IsEffectivelyVisible, UnexpectedPanes);
        window.Width = 1080;
        SampleVerification.WaitUntil(() => first.IsEffectivelyVisible && host.IsEffectivelyVisible, UnexpectedPanes);
        OverlaysVerification.Activate(second);
        SampleVerification.WaitUntil(() => host.StackDepth == 1 && host.CurrentPage != message, UnexpectedStack);
        window.Width = 380;
        SampleVerification.WaitUntil(() => !first.IsEffectivelyVisible && host.IsEffectivelyVisible, UnexpectedPanes);
        SampleVerification.Require(SampleVerification.Complete(window.Session.Navigation.GoBackAsync()) ==
                                   NavigationResult.Completed && host.StackDepth == 0 && section.StackDepth == 1 &&
                                   hint.IsVisible && !host.IsVisible && first.IsEffectivelyVisible,
            UnexpectedStack);
        var forward = controls.OfType<Button>().SingleOrDefault(item => item.Name == "ForwardMessage");
        SampleVerification.Require(forward?.IsEffectivelyEnabled == true, ForwardError);
        OverlaysVerification.Activate(forward!);
        SampleVerification.WaitUntil(() => host.StackDepth == 1 && !forward!.IsEffectivelyEnabled, ForwardError);
        var inbox = (InboxViewModel)host.DataContext!;
        SampleVerification.Require(host.CurrentPage?.DataContext is MessageViewModel viewModel &&
                                   viewModel.Message == inbox.Second, ForwardError);
        SampleVerification.Complete(window.Session.Navigation.GoBackAsync());
        VerifyPendingSelection(host);
    }

    private static void VerifyPendingSelection(NavigationPage host)
    {
        var inbox = (InboxViewModel)host.DataContext!;
        // Hold both requests before attachment so the check does not depend on animation speed.
        host.SetCurrentValue(AppShell.RegionProperty, null);
        Task latest;
        try
        {
            var superseded = inbox.OpenFirst();
            latest = inbox.OpenSecond();
            SampleVerification.WaitUntil(() => superseded.IsCompleted, PendingSelectionError);
            SampleVerification.Require(superseded.IsCompletedSuccessfully && !latest.IsCompleted,
                PendingSelectionError);
        }
        finally
        {
            host.SetCurrentValue(AppShell.RegionProperty, inbox.Reader);
        }

        SampleVerification.WaitUntil(() => latest.IsCompleted, PendingSelectionError);
        SampleVerification.Require(latest.IsCompletedSuccessfully && host.StackDepth == 1 &&
                                   host.CurrentPage?.DataContext is MessageViewModel viewModel &&
                                   viewModel.Message == inbox.Second, PendingSelectionError);
    }
}
