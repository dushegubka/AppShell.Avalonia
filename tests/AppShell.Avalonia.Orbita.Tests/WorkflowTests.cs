namespace AppShell.Avalonia.Orbita.Tests;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Orbita.ViewModels;
using global::AppShell.Avalonia.Orbita.ViewModels.Journal;
using global::AppShell.Avalonia.Orbita.Views;
using global::AppShell.Avalonia.Orbita.Views.Journal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Navigation.Contracts;
using AwesomeAssertions;

public sealed class WorkflowTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(8);

    [AvaloniaTheory(Timeout = 20000)]
    [InlineData(390, 844)]
    [InlineData(1024, 768)]
    [InlineData(1586, 992)]
    [InlineData(1829, 860)]
    public async Task Overview_OpensAnalysisAndNavigatesBack(int width, int height)
    {
        // Arrange
        var root = App.CreateWorkspace();
        var window = new Window { Width = width, Height = height, Content = root };
        window.Show();
        try
        {
            var vm = (MainViewModel)root.DataContext!;
            var host = root.FindControl<AppShellOverlayHost>("Layers")!;
            var nav = host.Session!.Navigation;

            // Act
            await vm.AnalyzeCommand.ExecuteAsync(null).WaitAsync(_timeout);
            var analysis = nav.Current.CurrentContent;
            var back = await nav.GoBackAsync().WaitAsync(_timeout);

            // Assert
            analysis.Should().BeOfType<AnalysisPage>();
            back.Should().Be(NavigationResult.Completed);
            nav.Current.CurrentContent.Should().BeOfType<OverviewPage>();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 20000)]
    public async Task Journal_DraftInBottomSheet_SubmitAndUndoUsesTheSameRecord()
    {
        // Arrange
        var root = App.CreateWorkspace();
        var window = new Window { Width = 390, Height = 844, Content = root };
        window.Show();
        try
        {
            var host = root.FindControl<AppShellOverlayHost>("Layers")!;
            var vm = (MainViewModel)root.DataContext!;
            var count = vm.Journal.Entries.Count;
            var editing = vm.ReportCommand.ExecuteAsync(null);
            await UntilAsync(() => host.BottomSheet is not null).WaitAsync(_timeout);
            var form = host.BottomSheet!.Content.Should().BeOfType<ReportForm>().Which;
            var draft = (ReportViewModel)form.DataContext!;
            draft.Comment = "Проверка";

            // Act
            draft.SubmitCommand.Execute(null);
            await UntilAsync(() => host.Toasts.Count > 0).WaitAsync(_timeout);
            var available = vm.ReportCommand.CanExecute(null);
            var sent = vm.Journal.Entries.First();
            var toast = host.Toasts.Single().Content.Should().BeOfType<TransferToast>().Which;
            ((TransferViewModel)toast.DataContext!).UndoCommand.Execute(null);
            await editing.WaitAsync(_timeout);

            // Assert
            available.Should().BeTrue("the toast must not lock the editor");
            sent.Comment.Should().Be("Проверка");
            vm.Journal.Entries.Should().HaveCount(count).And.NotContain(sent);
            host.Toasts.Should().BeEmpty();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 20000)]
    public async Task Edit_ResizeThroughPopupAndBack_PreservesTheDraftAndCancelsWithoutPublishing()
    {
        // Arrange
        var root = App.CreateWorkspace();
        var window = new Window { Width = 390, Height = 844, Content = root };
        window.Show();
        try
        {
            var host = root.FindControl<AppShellOverlayHost>("Layers")!;
            var vm = (MainViewModel)root.DataContext!;
            var count = vm.Journal.Entries.Count;
            var editing = vm.ReportCommand.ExecuteAsync(null);
            await UntilAsync(() => host.BottomSheet is not null).WaitAsync(_timeout);
            var form = (ReportForm)host.BottomSheet!.Content;
            var draft = (ReportViewModel)form.DataContext!;
            draft.Comment = "Черновик";

            // Act
            window.Width = 1080;
            window.UpdateLayout();
            await UntilAsync(() => host.BottomSheet is null).WaitAsync(_timeout);
            var pending = !editing.IsCompleted;
            window.Width = 390;
            window.UpdateLayout();
            await UntilAsync(() => host.BottomSheet is not null).WaitAsync(_timeout);
            var same = ReferenceEquals(host.BottomSheet!.Content, form);
            await host.Session!.Navigation.GoBackAsync().WaitAsync(_timeout);
            await editing.WaitAsync(_timeout);

            // Assert
            pending.Should().BeTrue();
            same.Should().BeTrue();
            draft.Comment.Should().Be("Черновик");
            host.BottomSheet.Should().BeNull();
            vm.Journal.Entries.Should().HaveCount(count);
        }
        finally
        {
            window.Close();
        }
    }

    private static async Task UntilAsync(Func<bool> ready)
    {
        var token = TestContext.Current.CancellationToken;
        while (!ready())
        {
            token.ThrowIfCancellationRequested();
            await Dispatcher.UIThread.Resume(DispatcherPriority.Background);
        }
    }
}
