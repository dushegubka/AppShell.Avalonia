namespace AppShell.Avalonia.Tests.Navigation;

using System.Windows.Input;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;

public sealed class PageLeaveCommandTests
{
    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task Back_WithPendingBoundCommand_WaitsAndHonorsDecision(bool useShellBack, bool leave)
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        Task back = useShellBack ? fixture.Session.Navigation.GoBackAsync() : fixture.Section.PopAsync();
        var answer = await command.GetAnswerAsync(back);

        // Assert
        back.IsCompleted.Should().BeFalse();
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);

        // Act
        answer(leave);
        await back;

        // Assert
        fixture.Section.CurrentPage.Should().BeSameAs(leave ? fixture.Root : fixture.Editor);
        command.ExecutionCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task SelectSectionAsync_WithBoundCommand_LeavesActiveTabUntilAllowed()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);
        var other = new ShellSectionId("other");

        // Act
        var rejected = fixture.Session.Navigation.SelectSectionAsync(other);
        var deny = await command.GetAnswerAsync(rejected);
        deny(false);

        // Assert
        (await rejected).Should().Be(NavigationResult.Rejected);
        fixture.Shell.ActiveItem.Should().BeSameAs(fixture.Section);

        // Act
        var accepted = fixture.Session.Navigation.SelectSectionAsync(other);
        var allow = await command.GetAnswerAsync(accepted);
        allow(true);

        // Assert
        (await accepted).Should().Be(NavigationResult.Completed);
        fixture.Shell.ActiveItem.Should().BeSameAs(fixture.Other);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task GoBackAsync_WithoutDeferral_RequiresExplicitPermission(bool canExecute, bool allow)
    {
        // Arrange
        var invocations = 0;
        var command = new TestCommand(request =>
        {
            invocations++;
            if (allow)
            {
                request.Allow();
            }
        }, canExecute);
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var result = await fixture.Session.Navigation.GoBackAsync();

        // Assert
        result.Should().Be(allow ? NavigationResult.Completed : NavigationResult.Rejected);
        invocations.Should().Be(canExecute ? 1 : 0);
        fixture.Section.CurrentPage.Should().BeSameAs(allow ? fixture.Root : fixture.Editor);
    }

    [AvaloniaFact]
    public async Task Back_WhenWindowClosesDuringDeferral_CancelsRequest()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var back = fixture.Section.PopAsync();
        var answer = await command.GetAnswerAsync(back);
        fixture.Window.Close();

        // Assert
        command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
        (await back).Should().BeNull();
        answer(true);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
    }

    [AvaloniaFact]
    public async Task Back_WhenBoundCommandIsReplaced_IgnoresPreviousPendingAnswer()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var first = fixture.Section.PopAsync();
        var staleAnswer = await command.GetAnswerAsync(first);
        fixture.Editor.LeaveCommand = new TestCommand(request => request.Allow());

        // Assert
        command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
        (await first).Should().BeNull();
        staleAnswer(true);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);

        // Act
        await fixture.Section.PopAsync();

        // Assert
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Root);
    }

    [AvaloniaFact]
    public async Task GoBackAsync_WhenCallerCancelsDeferral_PreservesPage()
    {
        // Arrange
        var command = new DeferredCommand();
        using var cancellation = new CancellationTokenSource();
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var back = fixture.Session.Navigation.GoBackAsync(cancellation.Token);
        var answer = await command.GetAnswerAsync(back);
        cancellation.Cancel();

        // Assert
        try
        {
            command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
            await FluentActions.Awaiting(() => back).Should().ThrowAsync<OperationCanceledException>();
            fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
        }
        finally
        {
            answer(false);
        }
    }

    [AvaloniaFact]
    public async Task Back_WhenSessionEndsDuringDeferral_PreservesPage()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var back = fixture.Section.PopAsync();
        var answer = await command.GetAnswerAsync(back);
        await fixture.Session.DisposeAsync();

        // Assert
        try
        {
            command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
            (await back).Should().BeNull();
            fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
        }
        finally
        {
            answer(false);
        }
    }

    [AvaloniaFact]
    public async Task SelectSectionAsync_WhileNativeBackAwaitsCommand_DoesNotPromptAgain()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);
        var back = fixture.Section.PopAsync();
        var answer = await command.GetAnswerAsync(back);

        // Act
        var select = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));

        // Assert
        try
        {
            (await Task.WhenAny(select, command.NextInvocation)).Should().BeSameAs(select);
            (await select).Should().Be(NavigationResult.Rejected);
            command.ExecutionCount.Should().Be(1);
            fixture.Shell.ActiveItem.Should().BeSameAs(fixture.Section);
        }
        finally
        {
            answer(false);
        }

        await back;
    }

    [AvaloniaFact]
    public async Task Back_WhenFactoryGuardRejects_SkipsBoundCommand()
    {
        // Arrange
        var invocations = 0;
        var command = new TestCommand(request =>
        {
            invocations++;
            request.Allow();
        });
        await using var fixture = new ShellFixture(command);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(fixture.Editor, CanLeaveAsync: _ => ValueTask.FromResult(false)))));

        // Act
        var removed = await fixture.Section.PopAsync();

        // Assert
        removed.Should().BeNull();
        invocations.Should().Be(0);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
    }

    [AvaloniaFact]
    public async Task ResetSectionAsync_InactivePageAndSessionEnds_CancelsDeferral()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new ShellFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);
        var select = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        (await command.GetAnswerAsync(select))(true);
        await select;

        // Act
        var reset = fixture.Session.Navigation.ResetSectionAsync(new ShellSectionId("docs"));
        var answer = await command.GetAnswerAsync(reset);
        await fixture.Session.DisposeAsync();

        // Assert
        try
        {
            command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
            (await reset).Should().Be(NavigationResult.HostUnavailable);
            fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
        }
        finally
        {
            answer(false);
        }
    }

    [AvaloniaFact]
    public async Task SelectSectionAsync_WhenFactoryGuardWaitsAndPageIsPopped_SkipsStaleCommand()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new ShellFixture(command);
        var firstCheck = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var request = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(fixture.Editor,
            CanLeaveAsync: _ =>
            {
                if (++calls != 1)
                {
                    return ValueTask.FromResult(true);
                }

                entered.SetResult();
                return new ValueTask<bool>(firstCheck.Task);
            })));
        await fixture.Session.Navigation.PushAsync(request);

        // Act
        var select = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        (await Task.WhenAny(entered.Task, select)).Should().BeSameAs(entered.Task);
        var back = fixture.Section.PopAsync();
        (await command.GetAnswerAsync(back))(true);
        await back;
        firstCheck.SetResult(true);

        // Assert
        (await Task.WhenAny(select, command.NextInvocation)).Should().BeSameAs(select);
        (await select).Should().Be(NavigationResult.Rejected);
        command.ExecutionCount.Should().Be(1);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Root);
    }

    private sealed class ShellFixture : IAsyncDisposable
    {
        public ShellFixture(ICommand command)
        {
            Editor = new GuardedPage { LeaveCommand = command };
            Section = new ShellSection { Id = "docs", Content = Root };
            Other = new ShellSection { Id = "other", Content = new ContentPage() };
            Shell = new AppShell { Session = Session };
            Shell.Items.Add(Section);
            Shell.Items.Add(Other);
            Window = new Window { Width = 480, Height = 400, Content = Shell };
            Window.Styles.Add(new FluentTheme());
            Shell.Theme = Window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            Window.Show();
            Section.PageTransition = null;
        }

        public GuardedPage Editor { get; }
        public ContentPage Root { get; } = new() { Content = "Root" };
        public ShellSection Section { get; }
        public ShellSection Other { get; }
        public AppShell Shell { get; }
        public AppShellSession Session { get; } = new();
        public Window Window { get; }

        public async ValueTask DisposeAsync()
        {
            if (Window.IsVisible)
            {
                Window.Close();
            }

            await Session.DisposeAsync();
        }
    }

    private sealed class TestCommand : ICommand
    {
        private readonly Action<PageLeaveRequest> _run;
        private readonly bool _canExecute;

        public TestCommand(Action<PageLeaveRequest> run, bool canExecute = true)
        {
            _run = run;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => _canExecute && parameter is PageLeaveRequest;

        public void Execute(object? parameter)
        {
            if (parameter is PageLeaveRequest request)
            {
                _run(request);
            }
        }
    }

    private sealed class DeferredCommand : ICommand
    {
        private TaskCompletionSource<Action<bool>> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task NextInvocation => _answer.Task;
        public int ExecutionCount { get; private set; }
        public CancellationToken CurrentCancellationToken { get; private set; }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => parameter is PageLeaveRequest;

        public void Execute(object? parameter)
        {
            var request = (PageLeaveRequest)parameter!;
            ExecutionCount++;
            CurrentCancellationToken = request.CancellationToken;
            var deferral = request.GetDeferral();

            _answer.SetResult(allow =>
            {
                using (deferral)
                {
                    if (allow)
                    {
                        request.Allow();
                    }
                }
            });
        }

        public async Task<Action<bool>> GetAnswerAsync(Task navigation)
        {
            var answer = _answer.Task;
            (await Task.WhenAny(answer, navigation)).Should().BeSameAs(answer);
            _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
            return await answer;
        }
    }
}

public sealed partial class GuardedPage : ContentPage
{
    public static readonly StyledProperty<ICommand?> LeaveCommandProperty =
        AvaloniaProperty.Register<GuardedPage, ICommand?>(nameof(LeaveCommand));

    public GuardedPage()
    {
        InitializeComponent();
    }

    public ICommand? LeaveCommand
    {
        get => GetValue(LeaveCommandProperty);
        set => SetValue(LeaveCommandProperty, value);
    }
}
