namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.SampleApp.Composition;
using global::AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using global::AppShell.Avalonia.SampleApp.ViewModels.Documents;
using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class NavigationVerification
{
    private const string GuardError = "A rejected section change must preserve the active document.";

    private const string ScopeError = "A page scope must survive theme changes and be released exactly once on Back.";

    private const string IsolationError = "Selecting a section in one window must leave the other unchanged.";

    private const string ThemeSwitchError = "The sample must expose a working alternate shell layout.";

    private const string TitleError = "Opening a renamed document must display the new title.";

    private const string DraftError = "A document draft must stay open when discarding changes is declined.";

    private const string DiScopeError = "Each scope must inject its own window session and navigation service.";

    private const string RegisteredPageError =
        "Typed navigation must open the registered page with its injected ViewModel.";

    private const string RegisteredPageLifetimeError = "The registered page must be disposed after Back closes it.";

    private const string ExistingDraftError = "Reopening an existing draft must preserve its ViewModel and edits.";

    private const string GeneratedDataError =
        "Generated navigation must deliver the flight input and return or dismiss the ticket.";

    internal static void VerifyNavigationSession(MainWindow window)
    {
        var navigation = window.Session.Navigation;
        var shell = window.ShellControl;
        var documents = (ShellSection)shell.Items[0]!;
        var document = new object();
        var allowLeave = false;
        var scope = new ObservedScope();
        SampleVerification.Require(SampleVerification.Complete(navigation.PushAsync(new ShellPageRequest(_ =>
            ValueTask.FromResult(new ShellPageContent(
                document, SampleVerification.DocumentName, scope, async _ =>
                {
                    await Task.Yield();
                    return allowLeave;
                }))))) == NavigationResult.Completed, SampleVerification.NavigationError);

        var settings = new ShellSectionId("settings");
        SampleVerification.Require(
            SampleVerification.Complete(navigation.SelectSectionAsync(settings)) == NavigationResult.Rejected &&
            ReferenceEquals(navigation.Current.CurrentContent, document), GuardError);
        OverlaysVerification.Activate(VisibleButton(window, "Template"));
        try
        {
            window.UpdateLayout();
            SampleVerification.Require(shell.Theme is not null, ThemeSwitchError);
            SampleVerification.Require(ReferenceEquals(shell.SelectedSection, documents) && scope.Disposals == 0,
                ScopeError);
            allowLeave = true;
            OverlaysVerification.Activate(VisibleButton(window, "Settings"));
            SampleVerification.WaitUntil(() => navigation.Current.Section == settings);
            OverlaysVerification.Activate(VisibleButton(window, "Documents"));
            SampleVerification.WaitUntil(() => ReferenceEquals(navigation.Current.CurrentContent, document));
        }
        finally
        {
            OverlaysVerification.Activate(VisibleButton(window, "Template"));
            window.UpdateLayout();
            SampleVerification.Require(shell.Theme is null, ThemeSwitchError);
        }

        var other = new MainWindow();
        other.Show();
        try
        {
            SampleVerification.Require(
                SampleVerification.Complete(other.Session.Navigation.SelectSectionAsync(settings)) ==
                NavigationResult.Completed &&
                ReferenceEquals(navigation.Current.CurrentContent, document), IsolationError);
        }
        finally
        {
            other.Close();
        }

        SampleVerification.Require(SampleVerification.Complete(navigation.GoBackAsync()) == NavigationResult.Completed,
            ScopeError);
        var released = window.Session.WhenPagesReleasedAsync();
        SampleVerification.WaitUntil(() => released.IsCompleted);
        released.GetAwaiter().GetResult();
        SampleVerification.Require(scope.Disposals == 1, ScopeError);
        Dispatcher.UIThread.RunJobs();
    }

    internal static Button VisibleButton(MainWindow window, string caption)
    {
        window.UpdateLayout();
        var matches = window.GetVisualDescendants().OfType<Button>().Where(button =>
            button.IsEffectivelyVisible && Equals(button.Content, caption));
        return AssertSingleButton(matches);
    }

    internal static void VerifyDocumentEditor(MainWindow window)
    {
        var shell = window.ShellControl;
        var session = window.Session;
        var title = window.GetVisualDescendants().OfType<TextBlock>().Single(item => item.Name == "DocumentName").Text;
        OverlaysVerification.Activate(VisibleButton(window, "Open document"));
        TextBox? editor = null;
        SampleVerification.WaitUntil(() =>
        {
            window.UpdateLayout();
            editor = window.GetVisualDescendants().OfType<TextBox>()
                .FirstOrDefault(candidate => candidate.IsEffectivelyVisible && candidate.Name == "DocumentEditor");
            return editor is not null;
        });
        var original = editor!.Text!;
        SampleVerification.Require(Equals(shell.SelectedSection?.CurrentPage?.Header, title), TitleError);
        OverlaysVerification.EnterName(editor, "Changed draft");
        OverlaysVerification.Activate(VisibleButton(window, "Template"));
        window.UpdateLayout();
        editor = window.GetVisualDescendants().OfType<TextBox>()
            .Single(candidate => candidate.IsEffectivelyVisible && candidate.Name == "DocumentEditor");
        SampleVerification.Require(editor.Text == "Changed draft", DraftError);
        OverlaysVerification.Activate(VisibleButton(window, "Template"));
        window.UpdateLayout();
        editor = window.GetVisualDescendants().OfType<TextBox>()
            .Single(candidate => candidate.IsEffectivelyVisible && candidate.Name == "DocumentEditor");
        SampleVerification.Require(editor.Text == "Changed draft", DraftError);

        var selection = session.Navigation.SelectSectionAsync(new ShellSectionId("settings"));
        SampleVerification.WaitUntil(() => window.OverlayHost.HasDialog);
        OverlaysVerification.Activate(VisibleButton(window, "Cancel"));
        SampleVerification.Require(SampleVerification.Complete(selection) == NavigationResult.Rejected &&
                                   shell.SelectedIndex == 0 &&
                                   editor.Text == "Changed draft", DraftError);

        OverlaysVerification.EnterName(editor, original);
        SampleVerification.Require(
            SampleVerification.Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, DraftError);
    }

    internal static void VerifyDependencyInjection()
    {
        VerifyDefaultSessionRegistration();
        var composition = new SampleComposition();
        try
        {
            RestorationVerification.Run(composition);
            var first = composition.CreateWindow();
            var second = composition.CreateWindow();
            try
            {
                first.Window.Show();
                second.Window.Show();
                SampleVerification.Require(!ReferenceEquals(first.Window.Session, second.Window.Session), DiScopeError);
                CompactLayoutVerification.VerifyDesktop(first.Window);
                VerifyWindowEvents(first.Window, second.Window);
                var settings = new ShellSectionId("settings");
                SampleVerification.Require(
                    SampleVerification.Complete(second.Window.Session.Navigation.SelectSectionAsync(settings)) ==
                    NavigationResult.Completed, DiScopeError);
                var section = first.Window.ShellControl.SelectedSection!;
                section.PageTransition = null;
                OverlaysVerification.Activate(VisibleButton(first.Window, "Open DI editor"));
                SampleVerification.WaitUntil(() => section.CurrentPage is RegisteredEditorPage);
                var page = (RegisteredEditorPage)section.CurrentPage!;
                SampleVerification.Require(page is { DataContext: DocumentEditorViewModel, IsDisposed: false },
                    RegisteredPageError);
                SampleVerification.Require(
                    SampleVerification.Complete(first.Window.Session.Navigation.GoBackAsync()) ==
                    NavigationResult.Completed,
                    RegisteredPageLifetimeError);
                CompleteDisposal(new ValueTask(first.Window.Session.WhenPagesReleasedAsync()));
                SampleVerification.Require(page.IsDisposed, RegisteredPageLifetimeError);

                VerifyExistingDraft(first.Window, section);
                VerifyGeneratedData(first.Window);
                ModalDismissalVerification.VerifyGuardedDelivery(first.Window, bottomSheet: false);
                ModalDismissalVerification.VerifyGuardedDelivery(first.Window, bottomSheet: true);
                ModalDismissalVerification.VerifyGeneratedPopupAndToast(first.Window);
                ModalDismissalVerification.VerifyAdaptiveDelivery(first.Window);
                NestedModalsVerification.VerifyNestedMeeting(first.Window);
                CompactLayoutVerification.Run(first.Window);
                OverlaysVerification.Activate(VisibleButton(first.Window, "Open document"));
                SampleVerification.WaitUntil(() =>
                    first.Window.Session.Navigation.Current.CurrentContent is DocumentEditorViewModel);
                SampleVerification.Require(second.Window.Session.Navigation.Current.Section == settings &&
                                           !second.Window.Session.Navigation.CanGoBack, DiScopeError);
            }
            finally
            {
                second.Window.Close();
                first.Window.Close();
                CompleteDisposal(second.DisposeAsync());
                CompleteDisposal(first.DisposeAsync());
            }
        }
        finally
        {
            CompleteDisposal(composition.DisposeAsync());
        }
    }

    private const string FlightLinkError = "The generated flight target did not open from the registered route.";
    private const string ScannerLinkError = "The scanner link did not open.";
    private const string ScannerReturnError = "The scanner did not return its linked result.";
    private const string DeliveryLinkError = "The delivery link did not attach its address form.";
    private const string SheetWidthError = "The delivery sheet must be centered and limited to 640 DIP.";

    private const string DeliveryCloseError = "The delivery form did not detach after cancellation.";

    private static void VerifyWindowEvents(MainWindow first, MainWindow second)
    {
        const string PanelError = "Each events panel must show only its own window's transitions.";
        first.UpdateLayout();
        second.UpdateLayout();
        first.ShowNavigationEvents();
        second.ShowNavigationEvents();
        first.UpdateLayout();
        second.UpdateLayout();

        static string? Last(MainWindow window) => window.EventsPanel.LatestNavigation.Text;

        SampleVerification.Require(first.EventsPanel.IsVisible && second.EventsPanel.IsVisible, PanelError);
        var untouched = Last(second);
        first.ShellControl.SelectedSection!.PageTransition = null;
        SampleVerification.Complete(first.Session.Navigation.PushAsync(new ShellPageRequest("Example")));
        SampleVerification.Require(Last(first)?.Contains("PagePushed", StringComparison.Ordinal) == true &&
                                   Last(second) == untouched, PanelError);
        SampleVerification.Complete(first.Session.Navigation.GoBackAsync());
        var popped = Last(first);
        second.ShellControl.SelectedIndex = 1;
        SampleVerification.Require(popped?.Contains("PagePopped", StringComparison.Ordinal) == true &&
                                   popped == Last(first) &&
                                   Last(second)?.Contains("SectionChanged", StringComparison.Ordinal) == true,
            PanelError);
        second.ShellControl.SelectedIndex = 0;
        first.ShowNavigationEvents(false);
        second.ShowNavigationEvents(false);
    }

    private static void VerifyGeneratedData(MainWindow window)
    {
        var navigation = window.Session.Navigation;
        var documents = navigation.Current.Section!.Value;
        SampleVerification.Require(
            SampleVerification.Complete(navigation.SelectSectionAsync(new ShellSectionId("travel"))) ==
            NavigationResult.Completed,
            GeneratedDataError);
        var travel = window.ShellControl.SelectedSection!;
        travel.PageTransition = null;
        window.UpdateLayout();

        OverlaysVerification.Activate(window.GetVisualDescendants().OfType<Button>()
            .Single(button => button is { Name: "TrackFlightButton", IsEffectivelyVisible: true }));
        SampleVerification.WaitUntil(() => travel.CurrentPage is FlightStatusPage);
        SampleVerification.Require(travel.CurrentPage!.DataContext is FlightStatusViewModel { Flight.Value: "TG 422" },
            GeneratedDataError);
        SampleVerification.Require(SampleVerification.Complete(navigation.GoBackAsync()) == NavigationResult.Completed,
            GeneratedDataError);

        OverlaysVerification.Activate(VisibleButton(window, "Open travel://flights/501"));
        SampleVerification.WaitUntil(() => travel.CurrentPage is FlightStatusPage && !travel.IsNavigating,
            FlightLinkError);
        var firstLeg = (FlightStatusPage)travel.CurrentPage!;
        SampleVerification.Require(firstLeg.DataContext is FlightStatusViewModel { Flight.Value: "TG 501" },
            GeneratedDataError);
        OverlaysVerification.Activate(VisibleButton(window, "Add connection"));
        SampleVerification.WaitUntil(() => travel.CurrentPage is FlightStatusPage &&
                                           !ReferenceEquals(firstLeg, travel.CurrentPage) &&
                                           !travel.IsNavigating, GeneratedDataError);
        var secondLeg = (FlightStatusPage)travel.CurrentPage!;
        var list = secondLeg.GetVisualDescendants().OfType<ListBox>().Single();
        SampleVerification.Require(list.ItemCount == 2, GeneratedDataError);
        list.SelectedIndex = 0;
        SampleVerification.Require(
            SampleVerification.Complete(navigation.GoBackAsync()) == NavigationResult.Completed &&
            list.SelectedIndex == -1 && ReferenceEquals(travel.CurrentPage, secondLeg), GeneratedDataError);
        SampleVerification.Require(
            SampleVerification.Complete(navigation.GoBackAsync()) == NavigationResult.Completed &&
            ReferenceEquals(travel.CurrentPage, firstLeg), GeneratedDataError);
        SampleVerification.Require(SampleVerification.Complete(navigation.GoBackAsync()) == NavigationResult.Completed,
            GeneratedDataError);

        var scan = window.GetVisualDescendants().OfType<Button>()
            .Single(button => button is { Name: "ScanTicketButton", IsEffectivelyVisible: true });
        OverlaysVerification.Activate(scan);
        SampleVerification.WaitUntil(() => travel.CurrentPage is TicketScannerPage);
        var scanner = (TicketScannerPage)travel.CurrentPage!;
        var viewModel = (TicketScannerViewModel)scanner.DataContext!;
        SampleVerification.Require(viewModel.Format == TicketFormat.Qr, GeneratedDataError);
        OverlaysVerification.Activate(scanner.AcceptButton);
        SampleVerification.WaitUntil(() =>
            window.TicketScanStatus?.Contains(viewModel.SampleTicket.Value, StringComparison.Ordinal) == true);
        var accepted = window.TicketScanStatus;

        OverlaysVerification.Activate(scan);
        SampleVerification.WaitUntil(() => travel.CurrentPage is TicketScannerPage);
        SampleVerification.Require(SampleVerification.Complete(navigation.GoBackAsync()) == NavigationResult.Completed,
            GeneratedDataError);
        SampleVerification.WaitUntil(() => !Equals(accepted, window.TicketScanStatus));

        VerifyScannerOpeningToken(navigation, travel);

        OverlaysVerification.Activate(VisibleButton(window, "Open travel://scan/Aztec"));
        SampleVerification.WaitUntil(() => travel.CurrentPage is TicketScannerPage && !travel.IsNavigating,
            ScannerLinkError);
        var linkedScanner = (TicketScannerPage)travel.CurrentPage!;
        SampleVerification.Require(linkedScanner.DataContext is TicketScannerViewModel { Format: TicketFormat.Aztec },
            GeneratedDataError);
        OverlaysVerification.Activate(linkedScanner.AcceptButton);
        SampleVerification.WaitUntil(() => Equals(accepted, window.TicketScanStatus), ScannerReturnError);

        OverlaysVerification.Activate(VisibleButton(window, "Open delivery link"));
        SampleVerification.WaitUntil(() =>
        {
            window.UpdateLayout();
            return window.OverlayHost.BottomSheet?.Content is DeliveryAddressView view &&
                   view.IsAttachedToVisualTree() && view.Bounds.Height > 0;
        }, DeliveryLinkError);
        var delivery = (DeliveryAddressView)window.OverlayHost.BottomSheet!.Content;
        SampleVerification.Require(delivery.DataContext is DeliveryAddressViewModel { Address: "42 Market Street" },
            GeneratedDataError);
        // Headless verifies the form and its lifetime independently of the animation clock.
        var pane = delivery.GetVisualAncestors().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        window.UpdateLayout();
        var hostWidth = window.OverlayHost.Bounds.Width;
        SampleVerification.Require(Math.Abs(pane.Bounds.Width - Math.Min(hostWidth, 640)) < 1 &&
                                   Math.Abs(pane.Bounds.Center.X - hostWidth / 2) < 1, SheetWidthError);
        ((DeliveryAddressViewModel)delivery.DataContext!).Cancel();
        SampleVerification.WaitUntil(() =>
        {
            window.UpdateLayout();
            return window.OverlayHost.BottomSheet is null && !delivery.IsAttachedToVisualTree();
        }, DeliveryCloseError);
        pane.ClearValue(global::Avalonia.Animation.Animatable.TransitionsProperty);

        SampleVerification.Require(
            SampleVerification.Complete(navigation.SelectSectionAsync(documents)) == NavigationResult.Completed,
            GeneratedDataError);
    }

    private static void VerifyScannerOpeningToken(INavigator navigation, ShellSection travel)
    {
        using var opening = new CancellationTokenSource();
        var pending = navigation.PushForResultAsync(AppShellPages.TicketScanner, TicketFormat.Qr, opening.Token);
        SampleVerification.WaitUntil(() => travel.CurrentPage is TicketScannerPage && !travel.IsNavigating,
            GeneratedDataError);

        // Cancellation after opening must not discard the ticket the user is about to confirm.
        opening.Cancel();
        var scanner = (TicketScannerPage)travel.CurrentPage!;
        var expected = ((TicketScannerViewModel)scanner.DataContext!).SampleTicket;
        OverlaysVerification.Activate(scanner.AcceptButton);
        var result = SampleVerification.Complete(pending);
        SampleVerification.Require(result is ShellPageResult<TicketCode>.Completed accepted &&
                                   accepted.Value == expected,
            GeneratedDataError);
    }

    private static void VerifyExistingDraft(MainWindow window, ShellSection section)
    {
        const string DraftText = "Draft edited before Back";
        var opener = VisibleButton(window, "Open existing draft");
        OverlaysVerification.Activate(opener);
        SampleVerification.WaitUntil(() => section.CurrentPage is RegisteredEditorPage);
        var page = (RegisteredEditorPage)section.CurrentPage!;
        var draft = (DocumentEditorViewModel)page.DataContext!;
        draft.Text = DraftText;
        SampleVerification.Require(
            SampleVerification.Complete(window.Session.Navigation.GoBackAsync()) == NavigationResult.Completed,
            ExistingDraftError);
        CompleteDisposal(new ValueTask(window.Session.WhenPagesReleasedAsync()));
        SampleVerification.Require(page.IsDisposed, ExistingDraftError);

        OverlaysVerification.Activate(opener);
        SampleVerification.WaitUntil(() => section.CurrentPage is RegisteredEditorPage);
        SampleVerification.Require(ReferenceEquals(section.CurrentPage!.DataContext, draft) && draft.Text == DraftText,
            ExistingDraftError);
        SampleVerification.Require(
            SampleVerification.Complete(window.Session.Navigation.GoBackAsync()) == NavigationResult.Completed,
            ExistingDraftError);
    }

    private static void VerifyDefaultSessionRegistration()
    {
        var services = new ServiceCollection().AddAppShellSession().BuildServiceProvider(validateScopes: true);
        try
        {
            var scope = services.CreateAsyncScope();
            try
            {
                var session = scope.ServiceProvider.GetRequiredService<AppShellSession>();
                SampleVerification.Require(session.PageScopeFactory is not null &&
                                           ReferenceEquals(session,
                                               scope.ServiceProvider.GetRequiredService<AppShellSession>()),
                    DiScopeError);
            }
            finally
            {
                CompleteDisposal(scope.DisposeAsync());
            }
        }
        finally
        {
            CompleteDisposal(services.DisposeAsync());
        }
    }

    private static void CompleteDisposal(ValueTask disposal)
    {
        var operation = disposal.AsTask();
        SampleVerification.WaitUntil(() => operation.IsCompleted);
        operation.GetAwaiter().GetResult();
    }

    private static Button AssertSingleButton(IEnumerable<Button> buttons)
    {
        var matches = buttons.Take(2).ToArray();
        SampleVerification.Require(matches.Length == 1, ThemeSwitchError);
        return matches[0];
    }
}
