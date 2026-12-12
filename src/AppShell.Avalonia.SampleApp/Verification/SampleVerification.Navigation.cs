namespace AppShell.Avalonia.SampleApp.Verification;

using Microsoft.Extensions.DependencyInjection;

using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.SampleApp.Composition;
using global::AppShell.Avalonia.SampleApp.ViewModels;
using global::AppShell.Avalonia.SampleApp.Views;

internal static partial class SampleVerification
{
    private const string GuardError = "A rejected section change must preserve the active document.";
    private const string ScopeError = "A page scope must survive theme changes and be released exactly once on Back.";
    private const string IsolationError = "Selecting a section in one window must leave the other unchanged.";
    private const string ThemeSwitchError = "The sample must expose a working alternate shell layout.";
    private const string DraftError = "A document draft must stay open when discarding changes is declined.";
    private const string DiScopeError = "Each scope must inject its own window session and navigation service.";
    private const string RegisteredPageError = "Typed navigation must open the registered page with its injected view model.";
    private const string RegisteredPageLifetimeError = "The registered page must be disposed after Back closes it.";
    private const string ExistingDraftError = "Reopening an existing draft must preserve its ViewModel and edits.";
    private const string GeneratedDataError = "Generated navigation must deliver the flight input and return or dismiss the ticket.";

    private static void VerifyNavigationSession(MainWindow window)
    {
        var navigation = window.Session.Navigation;
        var shell = window.ShellControl;
        var documents = (ShellSection)shell.Items[0]!;
        var document = new object();
        var allowLeave = false;
        var scope = new ObservedScope();
        Require(Complete(navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(
            document, DocumentName, scope, async _ =>
            {
                await Task.Yield();
                return allowLeave;
            }))))) == NavigationResult.Completed, NavigationError);

        var settings = new ShellSectionId("settings");
        Require(Complete(navigation.SelectSectionAsync(settings)) == NavigationResult.Rejected &&
            ReferenceEquals(navigation.Current.CurrentContent, document), GuardError);
        Activate(VisibleButton(window, "Use alternate layout"));
        try
        {
            window.UpdateLayout();
            Require(shell.Theme is ControlTheme, ThemeSwitchError);
            Require(ReferenceEquals(shell.SelectedSection, documents) && scope.Disposals == 0, ScopeError);
            allowLeave = true;
            Activate(VisibleButton(window, "Settings"));
            WaitUntil(() => navigation.Current.Section == settings);
            Activate(VisibleButton(window, "Documents"));
            WaitUntil(() => ReferenceEquals(navigation.Current.CurrentContent, document));
        }
        finally
        {
            Activate(VisibleButton(window, "Use alternate layout"));
            window.UpdateLayout();
            Require(shell.Theme is null, ThemeSwitchError);
        }

        var other = new MainWindow();
        other.Show();
        try
        {
            Require(Complete(other.Session.Navigation.SelectSectionAsync(settings)) == NavigationResult.Completed &&
                ReferenceEquals(navigation.Current.CurrentContent, document), IsolationError);
        }
        finally
        {
            other.Close();
        }

        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed, ScopeError);
        var released = window.Session.WhenPagesReleasedAsync();
        WaitUntil(() => released.IsCompleted);
        released.GetAwaiter().GetResult();
        Require(scope.Disposals == 1, ScopeError);
        Dispatcher.UIThread.RunJobs();
    }

    private static Button VisibleButton(MainWindow window, string caption)
    {
        window.UpdateLayout();
        var matches = window.GetVisualDescendants().OfType<Button>().Where(button =>
            button.IsEffectivelyVisible && Equals(button.Content, caption));
        return AssertSingleButton(matches);
    }

    private static void VerifyDocumentEditor(MainWindow window)
    {
        var shell = window.ShellControl;
        var session = window.Session;
        Activate(VisibleButton(window, "Open document"));
        TextBox? editor = null;
        WaitUntil(() =>
        {
            window.UpdateLayout();
            editor = window.GetVisualDescendants().OfType<TextBox>()
                .FirstOrDefault(candidate => candidate.IsEffectivelyVisible && candidate.Name == "DocumentEditor");
            return editor is not null;
        });
        var original = editor!.Text!;
        EnterName(editor, "Changed draft");
        Activate(VisibleButton(window, "Use alternate layout"));
        window.UpdateLayout();
        editor = window.GetVisualDescendants().OfType<TextBox>()
            .Single(candidate => candidate.IsEffectivelyVisible && candidate.Name == "DocumentEditor");
        Require(editor.Text == "Changed draft", DraftError);
        Activate(VisibleButton(window, "Use alternate layout"));
        window.UpdateLayout();
        editor = window.GetVisualDescendants().OfType<TextBox>()
            .Single(candidate => candidate.IsEffectivelyVisible && candidate.Name == "DocumentEditor");
        Require(editor.Text == "Changed draft", DraftError);

        var selection = session.Navigation.SelectSectionAsync(new ShellSectionId("settings"));
        WaitUntil(() => window.OverlayHost.HasDialog);
        Activate(VisibleButton(window, "Cancel"));
        Require(Complete(selection) == NavigationResult.Rejected && shell.SelectedIndex == 0 &&
            editor.Text == "Changed draft", DraftError);

        EnterName(editor, original);
        Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, DraftError);
    }

    private static void VerifyDependencyInjection()
    {
        VerifyDefaultSessionRegistration();
        var composition = new SampleComposition();
        try
        {
            var first = composition.CreateWindow();
            var second = composition.CreateWindow();
            try
            {
                first.Window.Show();
                second.Window.Show();
                Require(!ReferenceEquals(first.Window.Session, second.Window.Session), DiScopeError);
                var settings = new ShellSectionId("settings");
                Require(Complete(second.Window.Session.Navigation.SelectSectionAsync(settings)) ==
                    NavigationResult.Completed, DiScopeError);
                var section = first.Window.ShellControl.SelectedSection!;
                section.PageTransition = null;
                Activate(VisibleButton(first.Window, "Open DI editor"));
                WaitUntil(() => section.CurrentPage is RegisteredEditorPage);
                var page = (RegisteredEditorPage)section.CurrentPage!;
                Require(page is { DataContext: DocumentEditor, IsDisposed: false }, RegisteredPageError);
                Require(Complete(first.Window.Session.Navigation.GoBackAsync()) == NavigationResult.Completed,
                    RegisteredPageLifetimeError);
                CompleteDisposal(new ValueTask(first.Window.Session.WhenPagesReleasedAsync()));
                Require(page.IsDisposed, RegisteredPageLifetimeError);

                VerifyExistingDraft(first.Window, section);
                VerifyGeneratedData(first.Window);
                VerifyGuardedDelivery(first.Window, bottomSheet: false);
                VerifyGuardedDelivery(first.Window, bottomSheet: true);
                VerifyGeneratedPopupAndToast(first.Window);
                VerifyAdaptiveDelivery(first.Window);
                VerifyNestedMeeting(first.Window);
                Activate(VisibleButton(first.Window, "Open document"));
                WaitUntil(() => first.Window.Session.Navigation.Current.CurrentContent is DocumentEditor);
                Require(second.Window.Session.Navigation.Current.Section == settings &&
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

    private static void VerifyGeneratedData(MainWindow window)
    {
        var navigation = window.Session.Navigation;
        var documents = navigation.Current.Section!.Value;
        Require(Complete(navigation.SelectSectionAsync(new ShellSectionId("travel"))) == NavigationResult.Completed,
            GeneratedDataError);
        var travel = window.ShellControl.SelectedSection!;
        travel.PageTransition = null;
        window.UpdateLayout();

        Activate(window.GetVisualDescendants().OfType<Button>()
            .Single(button => button is { Name: "TrackFlightButton", IsEffectivelyVisible: true }));
        WaitUntil(() => travel.CurrentPage is FlightStatusPage);
        Require(travel.CurrentPage!.DataContext is FlightStatusViewModel { Flight.Value: "TG 422" }, GeneratedDataError);
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed, GeneratedDataError);

        Activate(VisibleButton(window, "Open travel://flights/501"));
        WaitUntil(() => travel.CurrentPage is FlightStatusPage && !travel.IsNavigating, GeneratedDataError);
        var firstLeg = (FlightStatusPage)travel.CurrentPage!;
        Require(firstLeg.DataContext is FlightStatusViewModel { Flight.Value: "TG 501" }, GeneratedDataError);
        Activate(VisibleButton(window, "Add connection"));
        WaitUntil(() => travel.CurrentPage is FlightStatusPage && !ReferenceEquals(firstLeg, travel.CurrentPage) &&
            !travel.IsNavigating, GeneratedDataError);
        var secondLeg = (FlightStatusPage)travel.CurrentPage!;
        var list = secondLeg.GetVisualDescendants().OfType<ListBox>().Single();
        Require(list.ItemCount == 2, GeneratedDataError);
        list.SelectedIndex = 0;
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed &&
            list.SelectedIndex == -1 && ReferenceEquals(travel.CurrentPage, secondLeg), GeneratedDataError);
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed &&
            ReferenceEquals(travel.CurrentPage, firstLeg), GeneratedDataError);
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed, GeneratedDataError);

        var scan = window.GetVisualDescendants().OfType<Button>()
            .Single(button => button is { Name: "ScanTicketButton", IsEffectivelyVisible: true });
        Activate(scan);
        WaitUntil(() => travel.CurrentPage is TicketScannerPage);
        var scanner = (TicketScannerPage)travel.CurrentPage!;
        var model = (TicketScannerViewModel)scanner.DataContext!;
        Require(model.Format == TicketFormat.Qr, GeneratedDataError);
        Activate(scanner.AcceptButton);
        WaitUntil(() => window.TicketScanStatus?.Contains(model.SampleTicket.Value, StringComparison.Ordinal) == true);
        var accepted = window.TicketScanStatus;

        Activate(scan);
        WaitUntil(() => travel.CurrentPage is TicketScannerPage);
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed, GeneratedDataError);
        WaitUntil(() => !Equals(accepted, window.TicketScanStatus));
        Require(Complete(navigation.SelectSectionAsync(documents)) == NavigationResult.Completed, GeneratedDataError);
    }

    private static void VerifyExistingDraft(MainWindow window, ShellSection section)
    {
        const string DraftText = "Draft edited before Back";
        var opener = VisibleButton(window, "Open existing draft");
        Activate(opener);
        WaitUntil(() => section.CurrentPage is RegisteredEditorPage);
        var page = (RegisteredEditorPage)section.CurrentPage!;
        var draft = (DocumentEditor)page.DataContext!;
        draft.Text = DraftText;
        Require(Complete(window.Session.Navigation.GoBackAsync()) == NavigationResult.Completed, ExistingDraftError);
        CompleteDisposal(new ValueTask(window.Session.WhenPagesReleasedAsync()));
        Require(page.IsDisposed, ExistingDraftError);

        Activate(opener);
        WaitUntil(() => section.CurrentPage is RegisteredEditorPage);
        Require(ReferenceEquals(section.CurrentPage!.DataContext, draft) && draft.Text == DraftText, ExistingDraftError);
        Require(Complete(window.Session.Navigation.GoBackAsync()) == NavigationResult.Completed, ExistingDraftError);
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
                Require(session.PageScopeFactory is not null &&
                    ReferenceEquals(session, scope.ServiceProvider.GetRequiredService<AppShellSession>()), DiScopeError);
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
        WaitUntil(() => operation.IsCompleted);
        operation.GetAwaiter().GetResult();
    }

    private static Button AssertSingleButton(IEnumerable<Button> buttons)
    {
        var matches = buttons.Take(2).ToArray();
        Require(matches.Length == 1, ThemeSwitchError);
        return matches[0];
    }

    private sealed class ObservedScope : IAsyncDisposable
    {
        public int Disposals { get; private set; }

        public async ValueTask DisposeAsync()
        {
            await Task.Yield();
            Disposals++;
        }
    }
}
