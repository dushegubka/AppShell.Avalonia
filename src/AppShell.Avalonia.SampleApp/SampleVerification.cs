namespace AppShell.Avalonia.SampleApp;

using System.Diagnostics;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

internal static class SampleVerification
{
    private const string CompactPlacementError = "Compact navigation should be at the bottom.";
    private const string WidePlacementError = "Wide navigation should be at the left.";
    private const string SelectionError = "The selected section should survive a resize.";
    private const string HistoryError = "Section history should survive selection and layout changes.";
    private const string IndependentHistoryError = "Opening a document should leave Settings at its root.";
    private const string TransitionTimeoutError = "The navigation transition timed out.";
    private const string BackError = "Back should return to the section root.";
    private const string ResultError = "The navigation service returned an unexpected result.";
    private const string WindowIsolationError = "Navigation in one window must leave the other window unchanged.";
    private const string DataTemplateError = "The page should present the supplied view model through the application's data template.";
    private const string DocumentTitle = "Verified document";
    private const string DocumentBody = "Text from the supplied model.";
    private const string ModalError = "Back should close the modal ahead of the page stack.";
    private const string InstanceError = "Navigation should publish the active model instance, even for equal data.";
    private const string OverlayError = "The overlay did not present its input or return the expected result.";
    private const string CustomThemeError = "The replacement theme must use the existing selection and page stack.";
    private const string GeneratedSectionError = "Generated sections must retain their pages and be selectable by ID.";
    private const string PageLifetimeError = "The factory's lifetime or async navigation guard did not follow its page.";
    private const string SelectionGuardError = "A guarded section must remain selected until leaving is confirmed.";
    private const string ToastUpdateError = "A keyed toast update must replace the visible entry and complete the previous request.";
    private const string SuccessMessage = "AppShell: navigation, page lifetimes, independent windows and typed overlays passed.";

    public static void Run()
    {
        var session = new AppShellSession();
        var window = new SampleWindow(session);
        Task<OverlayResult<string>>? pendingOnClose = null;
        var closeLifetime = new TestLifetime();
        window.Show();
        try
        {
            var shell = (AppShell)((AppShellOverlayHost)window.Content!).Content!;
            var documents = (ShellSection)shell.Items.First()!;
            var settings = (ShellSection)shell.Items.Last()!;
            var root = documents.NavigationStack.Single();
            window.UpdateLayout();
            Require(shell.TabPlacement == TabPlacement.Bottom, CompactPlacementError);
            VerifyTabPositions(shell, horizontal: true);
            TabbedPage.SetIsTabEnabled(settings, false);
            Require(shell.ContainerFromIndex(1)?.IsEnabled == false &&
                Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("settings"))) ==
                NavigationResult.Rejected, SelectionError);
            TabbedPage.SetIsTabEnabled(settings, true);

            var model = new SampleDetails(DocumentTitle, DocumentBody);
            documents.PageTransition = null;
            Require(Complete(session.Navigation.PushAsync(new ShellPageRequest(model))) == NavigationResult.Completed,
                ResultError);
            Require(session.Navigation.Current.Section == new ShellSectionId("documents") &&
                session.Navigation.CanGoBack && ReferenceEquals(session.Navigation.Current.CurrentContent, model), ResultError);
            var document = documents.NavigationStack.Last();
            window.UpdateLayout();
            Require(window.GetVisualDescendants().OfType<TextBlock>().Any(text =>
                text.IsEffectivelyVisible && text.Text == DocumentBody), DataTemplateError);
            var equalModel = new SampleDetails(DocumentTitle, DocumentBody);
            Require(Complete(session.Navigation.PushAsync(new ShellPageRequest(equalModel))) == NavigationResult.Completed,
                ResultError);
            Require(ReferenceEquals(session.Navigation.Current.CurrentContent, equalModel), InstanceError);
            Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed &&
                ReferenceEquals(session.Navigation.Current.CurrentContent, model), InstanceError);
            Require(settings.NavigationStack.Count == 1, IndependentHistoryError);

            Require(Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("settings"))) ==
                NavigationResult.Completed, ResultError);
            window.Width = 1000;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Require(shell.TabPlacement == TabPlacement.Left, WidePlacementError);
            VerifyTabPositions(shell, horizontal: false);
            Require(ReferenceEquals(shell.SelectedSection, settings), SelectionError);

            shell.SelectedIndex = 0;
            Require(session.Navigation.Current.Section == new ShellSectionId("documents"), SelectionError);
            Require(ReferenceEquals(documents.NavigationStack.Last(), document), HistoryError);
            VerifyCustomTheme(window, shell, document);
            Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, ResultError);
            Require(!documents.CanGoBack && ReferenceEquals(documents.NavigationStack.Single(), root), BackError);
            documents.ModalTransition = null;
            var modalContent = new SampleDetails(DocumentTitle, DocumentBody);
            var modal = new ContentPage { Content = modalContent };
            Complete(WithResultAsync(documents.PushModalAsync(modal)));
            Require(session.Navigation.CanGoBack &&
                ReferenceEquals(session.Navigation.Current.CurrentContent, modalContent), ModalError);
            Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed &&
                documents.ModalStack.Count == 0 && ReferenceEquals(documents.NavigationStack.Single(), root), ModalError);
            Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.NoHistory, ResultError);
            Require(Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("missing"))) ==
                NavigationResult.UnknownSection, ResultError);

            var otherSession = new AppShellSession();
            var otherWindow = new SampleWindow(otherSession);
            otherWindow.Show();
            try
            {
                Require(Complete(otherSession.Navigation.SelectSectionAsync(new ShellSectionId("settings"))) ==
                    NavigationResult.Completed, ResultError);
                Require(session.Navigation.Current.Section == new ShellSectionId("documents"), WindowIsolationError);
            }
            finally
            {
                otherWindow.Close();
            }

            VerifyGeneratedSections();
            VerifyOverlays(window, session);
            VerifyPageLifetimes(window, shell, session);
            VerifySelectionGuard(window, shell, session);
            var closeRequest = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(
                new SampleDetails(DocumentTitle, DocumentBody), Lifetime: closeLifetime)));
            Require(Complete(session.Navigation.PushAsync(closeRequest)) == NavigationResult.Completed, PageLifetimeError);
            pendingOnClose = session.Dialogs.ShowAsync<string, string>(DocumentTitle, static context => new RenameEditor(context));
            Dispatcher.UIThread.RunJobs();
            Require(((AppShellOverlayHost)window.Content!).HasDialog, OverlayError);
        }
        finally
        {
            window.Close();
        }

        Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.HostUnavailable, ResultError);
        Require(Complete(pendingOnClose!) is OverlayResult<string>.Closed { Reason: OverlayDismissal.HostClosed },
            OverlayError);
        Complete(WithResultAsync(session.WhenPagesReleasedAsync()));
        Require(closeLifetime.Disposals == 1, PageLifetimeError);
        Console.WriteLine(SuccessMessage);
    }

    private static void VerifySelectionGuard(SampleWindow window, AppShell shell, AppShellSession session)
    {
        var navigation = session.Navigation;
        var model = new SampleDetails(DocumentTitle, DocumentBody);
        var request = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(model,
            CanLeaveAsync: async _ => await session.Dialogs.ConfirmAsync(DocumentTitle))));
        Require(Complete(navigation.PushAsync(request)) == NavigationResult.Completed, SelectionGuardError);
        var layers = (AppShellOverlayHost)window.Content!;

        var select = navigation.SelectSectionAsync(new ShellSectionId("settings"));
        Dispatcher.UIThread.RunJobs();
        Require(shell.SelectedIndex == 0 && ReferenceEquals(navigation.Current.CurrentContent, model) &&
            layers.HasDialog && !select.IsCompleted, SelectionGuardError);
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed &&
            Complete(select) == NavigationResult.Rejected && shell.SelectedIndex == 0, SelectionGuardError);

        shell.ActiveItem = shell.Items[1];
        Dispatcher.UIThread.RunJobs();
        Require(shell.SelectedIndex == 0 && ReferenceEquals(shell.ActiveItem, shell.Items[0]) &&
            layers.HasDialog, SelectionGuardError);
        ((ConfirmationPrompt)layers.Dialog!.Content).CancelCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Require(shell.SelectedIndex == 0, SelectionGuardError);

        shell.SelectItemCommand.Execute(shell.Items[1]);
        Complete(WithResultAsync(WaitForDialogAsync(layers)));
        Require(shell.SelectedIndex == 0 && layers.HasDialog, SelectionGuardError);
        ((ConfirmationPrompt)layers.Dialog!.Content).ConfirmCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Complete(WithResultAsync(WaitForSectionAsync(navigation, new ShellSectionId("settings"))));
        Require(shell.SelectedIndex == 1, SelectionGuardError);
        Require(Complete(navigation.SelectSectionAsync(new ShellSectionId("documents"))) == NavigationResult.Completed,
            SelectionGuardError);
        Require(ReferenceEquals(navigation.Current.CurrentContent, model), SelectionGuardError);
        var pop = navigation.GoBackAsync();
        Dispatcher.UIThread.RunJobs();
        ((ConfirmationPrompt)layers.Dialog!.Content).ConfirmCommand.Execute(null);
        Require(Complete(pop) == NavigationResult.Completed, SelectionGuardError);
    }

    private static async Task WaitForDialogAsync(AppShellOverlayHost layers)
    {
        var timer = Stopwatch.StartNew();
        while (!layers.HasDialog && timer.Elapsed < TimeSpan.FromSeconds(4))
        {
            await Task.Delay(5);
        }

        Require(layers.HasDialog, SelectionGuardError);
    }

    private static async Task WaitForSectionAsync(IAppShellNavigation navigation, ShellSectionId section)
    {
        if (navigation.Current.Section == section)
        {
            return;
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnChanged(object? sender, NavigationSnapshot snapshot)
        {
            if (snapshot.Section == section)
            {
                completion.TrySetResult();
            }
        }

        navigation.Changed += OnChanged;
        try
        {
            await completion.Task.WaitAsync(TimeSpan.FromSeconds(4));
        }
        finally
        {
            navigation.Changed -= OnChanged;
        }
    }

    private static void VerifyPageLifetimes(SampleWindow window, AppShell shell, AppShellSession session)
    {
        var navigation = session.Navigation;
        var lifetime = new TestLifetime();
        var mayLeave = false;
        var request = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(
            new SampleDetails(DocumentTitle, DocumentBody), Lifetime: lifetime,
            CanLeaveAsync: async _ =>
            {
                await Task.Yield();
                return mayLeave;
            })));
        Require(Complete(navigation.PushAsync(request)) == NavigationResult.Completed, PageLifetimeError);
        window.UseCustomShellTheme(true);
        window.UpdateLayout();
        Require(lifetime.Disposals == 0, PageLifetimeError);
        var layers = (AppShellOverlayHost)window.Content!;
        layers.Content = null;
        window.UpdateLayout();
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.HostUnavailable &&
            lifetime.Disposals == 0, PageLifetimeError);
        layers.Content = shell;
        window.UpdateLayout();
        Require(navigation.CanGoBack && lifetime.Disposals == 0, PageLifetimeError);
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Rejected && navigation.CanGoBack &&
            lifetime.Disposals == 0, PageLifetimeError);
        mayLeave = true;
        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed, PageLifetimeError);
        Complete(WithResultAsync(session.WhenPagesReleasedAsync()));
        Require(lifetime.Disposals == 1, PageLifetimeError);
        window.UseCustomShellTheme(false);

        var rejected = new TestLifetime();
        var active = shell.SelectedSection!.NavigationStack.Last();
        active.Navigating += Reject;
        try
        {
            var refusedRequest = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(
                new SampleDetails(DocumentTitle, DocumentBody), Lifetime: rejected)));
            Require(Complete(navigation.PushAsync(refusedRequest)) == NavigationResult.Rejected, PageLifetimeError);
            Complete(WithResultAsync(session.WhenPagesReleasedAsync()));
            Require(rejected.Disposals == 1, PageLifetimeError);
        }
        finally
        {
            active.Navigating -= Reject;
        }
    }

    private static Task Reject(NavigatingFromEventArgs args)
    {
        args.Cancel = true;
        return Task.CompletedTask;
    }

    private sealed class TestLifetime : IAsyncDisposable
    {
        public int Disposals { get; private set; }

        public async ValueTask DisposeAsync()
        {
            await Task.Yield();
            Disposals++;
        }
    }

    private static void VerifyCustomTheme(SampleWindow window, AppShell shell, Page document)
    {
        window.UseCustomShellTheme(true);
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        var presenter = shell.GetVisualDescendants().OfType<ContentPresenter>()
            .Single(candidate => candidate.Name == "CustomPage");
        Require(ReferenceEquals(presenter.Content, shell.SelectedSection) &&
            shell.SelectedSection?.NavigationStack.LastOrDefault() == document, CustomThemeError);
        Require(window.GetVisualDescendants().OfType<TextBlock>().Any(text =>
            text.IsEffectivelyVisible && text.Text == DocumentBody), CustomThemeError);
        var settings = shell.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Settings"));
        Require(settings.Command?.CanExecute(settings.CommandParameter) == true, CustomThemeError);
        settings.Command!.Execute(settings.CommandParameter);
        Require(shell.SelectedSection?.Id == "settings", CustomThemeError);
        window.Width = 560;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Require(shell.TabPlacement == TabPlacement.Bottom && shell.SelectedSection?.Id == "settings", CustomThemeError);
        var documents = shell.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Documents"));
        documents.Command!.Execute(documents.CommandParameter);
        Require(ReferenceEquals(shell.SelectedSection?.NavigationStack.LastOrDefault(), document), CustomThemeError);
        window.UseCustomShellTheme(false);
        window.UpdateLayout();
        Require(ReferenceEquals(shell.SelectedSection?.NavigationStack.LastOrDefault(), document), CustomThemeError);
    }

    private static void VerifyGeneratedSections()
    {
        var session = new AppShellSession();
        var window = new SampleWindow(session);
        var shell = (AppShell)((AppShellOverlayHost)window.Content!).Content!;
        shell.Items.Clear();
        shell.SectionTemplate = new FuncDataTemplate<SectionModel>(static (model, _) => new ShellSection
        {
            Id = model!.Id,
            Header = model.Header,
            Content = new ContentPage()
        });
        shell.ItemsSource = new[] { new SectionModel("catalog", "Catalog"), new SectionModel("profile", "Profile") };
        window.Show();
        try
        {
            Require(Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("profile"))) == NavigationResult.Completed,
                GeneratedSectionError);
            var profile = shell.SelectedSection!;
            profile.PageTransition = null;
            Require(Complete(session.Navigation.PushAsync(new ShellPageRequest(DocumentBody))) == NavigationResult.Completed,
                GeneratedSectionError);
            Require(Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("catalog"))) == NavigationResult.Completed,
                GeneratedSectionError);
            Require(profile.NavigationStack.Count == 2, GeneratedSectionError);
            Require(Complete(session.Navigation.ResetSectionAsync(new ShellSectionId("profile"))) == NavigationResult.Completed &&
                profile.NavigationStack.Count == 1, GeneratedSectionError);
        }
        finally
        {
            window.Close();
        }
    }

    private readonly record struct SectionModel(string Id, string Header);

    private static void VerifyOverlays(Window window, AppShellSession session)
    {
        var host = (AppShellOverlayHost)window.Content!;
        RenameEditor? editor = null;
        object Create(OverlayContext<string, string> context) => editor = new RenameEditor(context);

        var dialog = session.Dialogs.ShowAsync<string, string>(DocumentTitle, Create);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Require(host.Dialog?.Content == editor && editor?.Name == DocumentTitle && !dialog.IsCompleted, OverlayError);
        var queued = session.Dialogs.ShowAsync<string, string>(DocumentBody, static context => new RenameEditor(context));
        Require(ReferenceEquals(host.Dialog?.Content, editor), OverlayError);
        editor!.Name = string.Empty;
        editor.Save.Execute(null);
        Require(Complete(dialog) is OverlayResult<string>.Completed { Value.Length: 0 }, OverlayError);
        Require(host.Dialog?.Content is RenameEditor { Name: DocumentBody }, OverlayError);
        Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, OverlayError);
        Require(Complete(queued) is OverlayResult<string>.Closed { Reason: OverlayDismissal.Dismissed } &&
            !host.HasDialog, OverlayError);
        var confirm = session.Dialogs.ConfirmAsync(DocumentTitle);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Require(window.GetVisualDescendants().OfType<TextBlock>().Any(text =>
            text.IsEffectivelyVisible && text.Text == DocumentTitle), OverlayError);
        ((ConfirmationPrompt)host.Dialog!.Content).ConfirmCommand.Execute(null);
        Require(Complete(confirm), OverlayError);
        var backDialog = session.Dialogs.ShowAsync<string, string>(DocumentTitle, Create);
        Dispatcher.UIThread.RunJobs();
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        window.RaiseEvent(back);
        Require(back.Handled && Complete(backDialog) is OverlayResult<string>.Closed
            { Reason: OverlayDismissal.Dismissed }, OverlayError);

        var toast = session.Toasts.ShowAsync<string, string>(DocumentTitle, Create);
        Dispatcher.UIThread.RunJobs();
        Require(host.Toasts.Count == 1 && editor?.Name == DocumentTitle && !toast.IsCompleted, OverlayError);
        editor!.Name = DocumentBody;
        editor.Save.Execute(null);
        Require(Complete(toast) is OverlayResult<string>.Completed { Value: DocumentBody } && host.Toasts.Count == 0,
            OverlayError);
        var timedToast = session.Toasts.ShowAsync<string, string>(DocumentTitle, static context => context.Input,
            TimeSpan.FromMilliseconds(20));
        Require(Complete(timedToast) is OverlayResult<string>.Closed { Reason: OverlayDismissal.TimedOut }, OverlayError);
        var key = new ToastKey("document-progress");
        var firstToast = session.Toasts.Show(key, DocumentTitle);
        Dispatcher.UIThread.RunJobs();
        var updatedToast = session.Toasts.Show(key, DocumentBody);
        Dispatcher.UIThread.RunJobs();
        Require(Complete(firstToast) == OverlayDismissal.Replaced && host.Toasts is [{ Content: DocumentBody }],
            ToastUpdateError);
        host.Toasts[0].DismissCommand.Execute(null);
        Require(Complete(updatedToast) == OverlayDismissal.Dismissed && host.Toasts.Count == 0, ToastUpdateError);

        var popup = session.Popups.ShowAsync<string, string>(new PopupAnchorId("rename"), DocumentTitle, Create);
        Dispatcher.UIThread.RunJobs();
        Require(!popup.IsCompleted && editor?.Name == DocumentTitle, OverlayError);
        editor!.Save.Execute(null);
        Require(Complete(popup) is OverlayResult<string>.Completed { Value: DocumentTitle }, OverlayError);
        var missingAnchor = session.Popups.ShowAsync<string, string>(new PopupAnchorId("missing"), DocumentTitle, Create);
        Require(Complete(missingAnchor) is OverlayResult<string>.Closed { Reason: OverlayDismissal.AnchorUnavailable },
            OverlayError);
        var lostAnchor = session.Popups.ShowAsync<string, string>(new PopupAnchorId("rename"), DocumentTitle, Create);
        Dispatcher.UIThread.RunJobs();
        var anchor = window.GetVisualDescendants().OfType<Control>()
            .Single(control => AppShellOverlayHost.GetPopupAnchor(control) == "rename");
        anchor.IsVisible = false;
        Require(Complete(lostAnchor) is OverlayResult<string>.Closed { Reason: OverlayDismissal.AnchorUnavailable },
            OverlayError);
        anchor.IsVisible = true;
    }

    private static async Task<bool> WithResultAsync(Task operation)
    {
        await operation;
        return true;
    }

    private static void VerifyTabPositions(AppShell shell, bool horizontal)
    {
        var tabs = shell.GetVisualDescendants().OfType<TabItem>().Where(tab => tab.IsEffectivelyVisible).ToArray();
        var first = tabs.ElementAtOrDefault(0)?.TranslatePoint(default, shell);
        var second = tabs.ElementAtOrDefault(1)?.TranslatePoint(default, shell);
        var valid = first is { } start && second is { } end &&
            (horizontal ? start.X < end.X && Math.Abs(start.Y - end.Y) < 1 :
                start.Y < end.Y && Math.Abs(start.X - end.X) < 1);
        Require(valid, horizontal ? CompactPlacementError : WidePlacementError);
    }

    private static T Complete<T>(Task<T> transition)
    {
        var timer = Stopwatch.StartNew();
        while (!transition.IsCompleted && timer.Elapsed < TimeSpan.FromSeconds(5))
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(2);
        }

        Require(transition.IsCompleted, TransitionTimeoutError);
        return transition.GetAwaiter().GetResult();
    }

    private static void Require(bool expected, string message)
    {
        if (!expected)
        {
            throw new InvalidOperationException(message);
        }
    }
}
