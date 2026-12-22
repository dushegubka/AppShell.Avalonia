namespace AppShell.Avalonia.Dispatch.Tests.Desk;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Dispatch.Composition;
using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;
using global::AppShell.Avalonia.Dispatch.ViewModels.Trains;
using global::AppShell.Avalonia.Dispatch.ViewModels.Forms;
using global::AppShell.Avalonia.Dispatch.Views;
using global::AppShell.Avalonia.Dispatch.Views.Trains;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Hosting;

public sealed class WorkspaceTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaFact]
    public async Task Playback_TwoDesks_ShareStartPauseAndGlobalReset()
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var main = container.CreateAsyncScope();
        await using var copy = container.CreateAsyncScope();
        var first = main.ServiceProvider.GetRequiredService<DeskViewModel>();
        var second = copy.ServiceProvider.GetRequiredService<DeskViewModel>();

        // Act
        first.PlayCommand.Execute(null);

        // Assert
        second.Playing.Should().BeTrue();
        second.PlayCommand.Execute(null);
        first.Playing.Should().BeFalse();
        second.Playing.Should().BeFalse();
        second.PlayCommand.Execute(null);
        first.Shift.Reset();
        second.Playing.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Note_InteractiveToast_AddsTrimmedTextToJournalAndReleasesSlot()
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Show();
        try
        {
            await ReadyAsync(() => desk.Inspector.Current.CurrentContent is not null);
            var active = window.GetVisualDescendants().OfType<TrainPage>().Single();
            var model = (TrainViewModel)active.DataContext!;
            var host = window.GetVisualDescendants().OfType<AppShellOverlayHost>().First();

            // Act
            var note = model.NoteCommand.ExecuteAsync(null);
            await ReadyAsync(() => host.Toasts.Any(toast => toast.Content is UserControl));
            var editor = (NoteViewModel)((UserControl)host.Toasts.Single().Content!).DataContext!;
            editor.Text = "  Машинист подтвердил посадку  ";
            editor.SendCommand.Execute(null);
            await note.WaitAsync(_timeout);

            // Assert
            desk.Shift.Log[0].Detail.Should().Be("Машинист подтвердил посадку");
            desk.Shift.Log[0].Train.Should().Be(742);
            host.Toasts.Should().BeEmpty();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task DuplicateSession_RestoresNestedItineraryWithoutSharingSelectionOrHistory()
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var originalScope = container.CreateAsyncScope();
        await using var cloneScope = container.CreateAsyncScope();
        var original = originalScope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = originalScope.ServiceProvider.GetRequiredService<DeskViewModel>();
        var copy = cloneScope.ServiceProvider.GetRequiredService<MirrorWindow>();
        var next = cloneScope.ServiceProvider.GetRequiredService<DeskViewModel>();
        original.Show();
        try
        {
            await ReadyAsync(() => desk.Inspector.Current.CurrentContent is not null);
            await desk.OpenRunCommand.ExecuteAsync(desk.Shift.Find(751)).WaitAsync(_timeout);
            var active = original.GetVisualDescendants().OfType<TrainPage>().Single();
            await ((TrainViewModel)active.DataContext!).ItineraryCommand.ExecuteAsync(null).WaitAsync(_timeout);
            desk.Review.SelectCommand.Execute(desk.Shift.Requests.Last());
            var state = await desk.CaptureAsync(TestContext.Current.CancellationToken).WaitAsync(_timeout);

            // Act
            copy.Show();
            copy.UpdateLayout();
            var restored = await next.RestoreAsync(state, TestContext.Current.CancellationToken).WaitAsync(_timeout);

            // Assert
            restored.Should().Be(NavigationResult.Completed);
            next.Shift.Should().BeSameAs(desk.Shift);
            next.Schedule.Selected.Number.Should().Be(751);
            next.Review.Comparison!.Ticket.Should().BeSameAs(desk.Review.Comparison!.Ticket);
            next.Inspector.CanGoBack.Should().BeTrue();
            (await next.Session.Navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            desk.Inspector.CanGoBack.Should().BeTrue();
            next.Inspector.CanGoBack.Should().BeFalse();
        }
        finally
        {
            copy.Close();
            original.Close();
        }
    }

    [AvaloniaFact]
    public async Task SwitchRun_WithNestedItinerary_ReplacesHistoryAndKeepsDashboard()
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Show();
        try
        {
            var inspector = window.GetVisualDescendants().OfType<NavigationPage>()
                .Single(page => page.Name == "InspectorStack");
            await ReadyAsync(() => inspector.CurrentPage?.DataContext is TrainViewModel);
            var first = inspector.CurrentPage!.DataContext.Should().BeOfType<TrainViewModel>().Which;
            await first.ItineraryCommand.ExecuteAsync(null).WaitAsync(_timeout);
            desk.Inspector.CanGoBack.Should().BeTrue();

            // Act
            await desk.OpenRunCommand.ExecuteAsync(desk.Shift.Find(751)).WaitAsync(_timeout);

            // Assert
            desk.Inspector.CanGoBack.Should().BeFalse();
            var active = inspector.CurrentPage!.DataContext.Should().BeOfType<TrainViewModel>().Which;
            active.Run.Number.Should().Be(751);
            await active.ItineraryCommand.ExecuteAsync(null).WaitAsync(_timeout);
            (await desk.Session.Navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            inspector.CurrentPage!.DataContext.Should().BeSameAs(active);
            desk.Inspector.CanGoForward.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Checkpoint_CompletedResultAndBack_KeepCommittedStop()
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Show();
        try
        {
            await ReadyAsync(() => desk.Inspector.Current.CurrentContent is not null);
            var active = window.GetVisualDescendants().OfType<TrainPage>().Single();
            var model = (TrainViewModel)active.DataContext!;

            // Act
            var pick = model.PinCommand.ExecuteAsync(null);
            await ReadyAsync(() => window.GetVisualDescendants().OfType<CheckpointPage>().Any());
            var picker =
                (CheckpointViewModel)window.GetVisualDescendants().OfType<CheckpointPage>().Single().DataContext!;
            await picker.PickCommand.ExecuteAsync(model.Run.Stops[4]).WaitAsync(_timeout);
            await pick.WaitAsync(_timeout);
            var cancel = model.PinCommand.ExecuteAsync(null);
            await ReadyAsync(() => window.GetVisualDescendants().OfType<CheckpointPage>().Any());
            await desk.Session.Navigation.GoBackAsync().WaitAsync(_timeout);
            await cancel.WaitAsync(_timeout);

            // Assert
            model.HasPin.Should().BeTrue();
            model.NextStop.Should().Be(model.Run.Stops[4]);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task CatalogLink_OpensRequestedTrainAndBackReturnsToList()
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Show();
        try
        {
            await ReadyAsync(() => desk.Inspector.Current.CurrentContent is not null);
            var main = desk.Session.Navigation;
            await main.SelectSectionAsync(new global::AppShell.Avalonia.Navigation.Sections.ShellSectionId(
                DeskSections.Trains)).WaitAsync(_timeout);

            // Act
            await desk.OpenLinkCommand.ExecuteAsync(desk.Shift.Find(6215)).WaitAsync(_timeout);
            await ReadyAsync(() => window.GetVisualDescendants().OfType<TrainPage>().Any());

            // Assert
            var page = window.GetVisualDescendants().OfType<TrainPage>().Single();
            ((TrainViewModel)page.DataContext!).Run.Number.Should().Be(6215);
            (await main.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            main.Current.Section!.Value.Value.Should().Be(DeskSections.Trains);
            main.CanGoForward.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task CompactReview_BackRevealsQueueWithoutDroppingDraft()
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Width = 380;
        window.Show();
        try
        {
            await desk.ReviewCommand.ExecuteAsync(null).WaitAsync(_timeout);
            window.UpdateLayout();
            var requests = window.GetVisualDescendants()
                .OfType<global::AppShell.Avalonia.Dispatch.Controls.Desk.RequestsView>().Single();
            var count = desk.Shift.Requests.Count;
            desk.Review.SelectCommand.Execute(desk.Shift.Requests.Last());
            window.UpdateLayout();
            requests.IsEffectivelyVisible.Should().BeFalse();

            // Act
            var back = await desk.Session.Navigation.GoBackAsync().WaitAsync(_timeout);
            window.UpdateLayout();

            // Assert
            back.Should().Be(NavigationResult.Completed);
            requests.IsEffectivelyVisible.Should().BeTrue();
            desk.Shift.Requests.Should().HaveCount(count);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1320)]
    [InlineData(400)]
    public async Task Revision_NestedCrewPicker_ReturnsToDraftThenUpdatesSharedQueue(int width)
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Width = width;
        window.Show();
        var host = window.GetVisualDescendants().OfType<AppShellOverlayHost>().First();
        try
        {
            var count = desk.Shift.Requests.Count;
            var edit = desk.EditCommand.ExecuteAsync(desk.Shift.Find(742));
            await ReadyAsync(() => Form<RevisionViewModel>(host) is not null);
            var form = Form<RevisionViewModel>(host)!;
            form.ReduceCommand.Execute(null);

            // Act
            var choose = form.PickCrewCommand.ExecuteAsync(null);
            await ReadyAsync(() => Form<CrewPickerViewModel>(host) is not null);
            Form<CrewPickerViewModel>(host)!.ChooseCommand.Execute(desk.Shift.Crews[2]);
            await choose.WaitAsync(_timeout);

            // Assert
            form.Crew.Should().BeSameAs(desk.Shift.Crews[2]);
            form.Delay.Should().Be(11);
            form.SubmitCommand.Execute(null);
            await edit.WaitAsync(_timeout);
            desk.Shift.Requests.Count.Should().Be(count + 1);
            desk.Shift.Find(742).Delay.Should().Be(12);
        }
        finally
        {
            window.Close();
        }
    }

    private static T? Form<T>(AppShellOverlayHost host) where T : class =>
        ((host.Dialog ?? host.BottomSheet)?.Content as Control)?.DataContext as T;

    private static async Task ReadyAsync(Func<bool> ready)
    {
        using var limit = new CancellationTokenSource(_timeout);
        while (!ready())
        {
            limit.Token.ThrowIfCancellationRequested();
            await Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Background);
        }
    }
}
