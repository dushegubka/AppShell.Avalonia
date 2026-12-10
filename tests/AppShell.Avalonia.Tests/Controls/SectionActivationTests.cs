namespace AppShell.Avalonia.Tests.Controls;

using System.Windows.Input;
using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;

public sealed class SectionActivationTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task LazySection_CreatesRootOnFirstSelectionAndRetainsItAcrossVisits()
    {
        // Arrange
        var creations = 0;
        var section = new ShellSection
        {
            Id = "lazy",
            Header = "Lazy section",
            RootPageRequest = new ShellPageRequest(_ =>
            {
                creations++;
                return ValueTask.FromResult(new ShellPageContent("lazy root"));
            })
        };
        await using var fixture = new Fixture(EagerSection(), section);

        // Assert
        fixture.Shell.NavigationItems.Select(item => item.Section.Header).Should().Equal("Main", "Lazy section");
        creations.Should().Be(0);
        section.NavigationStack.Should().BeEmpty();

        // Act
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"))).Should()
            .Be(NavigationResult.Completed);
        var page = section.CurrentPage;
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"))).Should()
            .Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"))).Should()
            .Be(NavigationResult.Completed);

        // Assert
        creations.Should().Be(1);
        section.CurrentPage.Should().BeSameAs(page);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("lazy root");
    }

    [AvaloniaFact]
    public async Task LazySection_InitialSelectionStartsFactoryWithoutExplicitNavigation()
    {
        // Arrange
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var section = new ShellSection
        {
            RootPageRequest = new ShellPageRequest(_ =>
            {
                started.TrySetResult();
                return ValueTask.FromResult(new ShellPageContent("initial root"));
            })
        };

        // Act
        await using var fixture = new Fixture(section);
        await started.Task.WaitAsync(_timeout);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("initial root");
    }

    [AvaloniaFact]
    public async Task LazySection_SectionRemovalCancelsFactoryAndDisposesItsLateResult()
    {
        // Arrange
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var resource = new TrackingLifetime();
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(cancellationToken =>
            {
                started.TrySetResult(cancellationToken);
                return new ValueTask<ShellPageContent>(finished.Task);
            })
        };
        await using var fixture = new Fixture(EagerSection(), section);
        var opening = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"));

        // Act
        CancellationToken token;
        try
        {
            token = await started.Task.WaitAsync(_timeout);
            fixture.Shell.Items.Remove(section);
        }
        finally
        {
            finished.TrySetResult(new ShellPageContent("discarded root", Lifetime: resource));
        }

        // Assert
        token.IsCancellationRequested.Should().BeTrue();
        (await opening.WaitAsync(_timeout)).Should().Be(NavigationResult.UnknownSection);
        section.NavigationStack.Should().BeEmpty();
        await resource.ReleasedTask.WaitAsync(_timeout);
    }

    [AvaloniaFact]
    public async Task LazySection_ReaddingSectionCreatesANewRootAfterOwnedRootWasReleased()
    {
        // Arrange
        var creations = 0;
        var firstLifetime = new TrackingLifetime();
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(_ => ValueTask.FromResult(
                new ShellPageContent(++creations, Lifetime: creations == 1 ? firstLifetime : null)))
        };
        await using var fixture = new Fixture(EagerSection(), section);
        var id = new ShellSectionId("lazy");
        await fixture.Session.Navigation.SelectSectionAsync(id);
        var first = section.CurrentPage;

        // Act
        fixture.Shell.Items.Remove(section);
        await fixture.Session.WhenPagesReleasedAsync();
        fixture.Shell.Items.Add(section);
        await fixture.Session.Navigation.SelectSectionAsync(id);

        // Assert
        firstLifetime.Released.Should().BeTrue();
        creations.Should().Be(2);
        section.CurrentPage.Should().NotBeSameAs(first);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task LazySection_ReaddingSectionDoesNotRestoreItsRemovedModal()
    {
        // Arrange
        var section = new ShellSection
        {
            Id = "lazy",
            ModalTransition = null,
            RootPageRequest = new ShellPageRequest("lazy root")
        };
        await using var fixture = new Fixture(EagerSection(), section);
        var id = new ShellSectionId("lazy");
        await fixture.Session.Navigation.SelectSectionAsync(id);
        await section.PushModalAsync(new ContentPage { Content = "old modal" });
        var modalOwner = (await fixture.Session.StackNavigation.GetCurrentPageAsync())!;

        // Act
        fixture.Shell.Items.Remove(section);
        fixture.Shell.Items.Add(section);
        (await fixture.Session.Navigation.SelectSectionAsync(id)).Should().Be(NavigationResult.Completed);

        // Assert
        section.ModalStack.Should().BeEmpty();
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("lazy root");
        (await modalOwner.Toasts.Show("late toast").WaitAsync(_timeout)).Should()
            .Be(global::AppShell.Avalonia.Overlays.OverlayDismissal.OwnerClosed);
    }

    [AvaloniaFact]
    public async Task LazySection_ReaddingSectionStartsWithoutAwaitingItsCancelledFactory()
    {
        // Arrange
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var obsolete = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var oldLifetime = new TrackingLifetime();
        var attempts = 0;
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(token =>
            {
                if (++attempts == 1)
                {
                    started.TrySetResult(token);
                    return new ValueTask<ShellPageContent>(obsolete.Task);
                }

                return ValueTask.FromResult(new ShellPageContent("new root"));
            })
        };
        await using var fixture = new Fixture(EagerSection(), section);

        // Act
        fixture.Shell.SelectItemCommand.Execute(section);
        var firstToken = await started.Task.WaitAsync(_timeout);
        try
        {
            fixture.Shell.Items.Remove(section);
            fixture.Shell.Items.Add(section);
            var outcome = await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy")).WaitAsync(_timeout);

            // Assert
            outcome.Should().Be(NavigationResult.Completed);
            fixture.Session.Navigation.Current.CurrentContent.Should().Be("new root");
        }
        finally
        {
            obsolete.TrySetResult(new ShellPageContent("obsolete root", Lifetime: oldLifetime));
        }

        await oldLifetime.ReleasedTask.WaitAsync(_timeout);
        firstToken.IsCancellationRequested.Should().BeTrue();
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("new root");
    }

    [AvaloniaFact]
    public async Task LazySection_RemovalReleasesNavigationWhileFactoryFinishes()
    {
        // Arrange
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var discarded = new TrackingLifetime();
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(_ =>
            {
                started.TrySetResult();
                return new ValueTask<ShellPageContent>(finished.Task);
            })
        };
        await using var fixture = new Fixture(EagerSection(), section);
        var opening = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"));
        await started.Task.WaitAsync(_timeout);

        // Act
        try
        {
            fixture.Shell.Items.Remove(section);

            // Assert
            (await opening.WaitAsync(_timeout)).Should().Be(NavigationResult.UnknownSection);
            (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main")).WaitAsync(_timeout))
                .Should().Be(NavigationResult.Completed);
            discarded.Released.Should().BeFalse();
        }
        finally
        {
            finished.TrySetResult(new ShellPageContent("late root", Lifetime: discarded));
        }

        await discarded.ReleasedTask.WaitAsync(_timeout);
        section.NavigationStack.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task LazySection_DetachmentBeforeQueuedPushContinuesRejectsThePush()
    {
        // Arrange
        var root = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var section = new ShellSection
        {
            RootPageRequest = new ShellPageRequest(_ => new ValueTask<ShellPageContent>(root.Task))
        };
        await using var fixture = new Fixture(section);
        var navigation = fixture.Session.Navigation;
        navigation.Changed += (_, snapshot) =>
        {
            if (Equals(snapshot.CurrentContent, "lazy root"))
            {
                Dispatcher.UIThread.Post(() => fixture.Window.Content = null, DispatcherPriority.Send);
            }
        };
        var pushing = navigation.PushAsync(new ShellPageRequest("detail"));
        Dispatcher.UIThread.RunJobs();

        // Act
        root.TrySetResult(new ShellPageContent("lazy root"));

        // Assert
        (await pushing.WaitAsync(_timeout)).Should().Be(NavigationResult.HostUnavailable);
        section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task LazySection_FailedFactoryRetriesOnlyOnTheNextExplicitSelection()
    {
        // Arrange
        var attempts = 0;
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(_ => ++attempts == 1
                ? ValueTask.FromException<ShellPageContent>(new InvalidOperationException())
                : ValueTask.FromResult(new ShellPageContent("retried root")))
        };
        await using var fixture = new Fixture(EagerSection(), section);
        var failures = 0;
        fixture.Shell.NavigationFailed += (_, _) => failures++;
        var id = new ShellSectionId("lazy");

        // Act
        var first = await fixture.Session.Navigation.SelectSectionAsync(id);
        Dispatcher.UIThread.RunJobs();

        // Assert
        first.Should().Be(NavigationResult.Rejected);
        attempts.Should().Be(1);
        failures.Should().Be(1);
        section.NavigationStack.Should().BeEmpty();

        // Act
        var second = await fixture.Session.Navigation.SelectSectionAsync(id);

        // Assert
        second.Should().Be(NavigationResult.Completed);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("retried root");
    }

    [AvaloniaFact]
    public async Task Reselect_ExplicitActivationResetsTheStackThenCanRunRootCommand()
    {
        // Arrange
        var section = EagerSection();
        var command = new CountingCommand();
        section.ResetOnReselect = true;
        section.ReselectCommand = command;
        section.ReselectCommandParameter = "root";
        await using var fixture = new Fixture(section);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("detail"));

        // Act
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        section.NavigationStack.Should().HaveCount(2);
        command.Parameters.Should().BeEmpty();

        // Act
        fixture.Shell.SelectItemCommand.Execute(section);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        section.NavigationStack.Should().HaveCount(1);
        command.Parameters.Should().BeEmpty();

        // Act
        fixture.Shell.SelectItemCommand.Execute(section);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        command.Parameters.Should().Equal("root");
    }

    [AvaloniaFact]
    public async Task Reselect_NativeTabClickInvokesCommandOnce()
    {
        // Arrange
        var section = EagerSection();
        var command = new CountingCommand();
        section.ReselectCommand = command;
        await using var fixture = new Fixture(section);
        fixture.Window.UpdateLayout();
        var tab = fixture.Shell.ContainerFromIndex(0)!;
        var position = tab.TranslatePoint(new Point(tab.Bounds.Width / 2, tab.Bounds.Height / 2), fixture.Window)!.Value;

        // Act
        fixture.Window.MouseDown(position, MouseButton.Left);
        fixture.Window.MouseUp(position, MouseButton.Left);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        command.Parameters.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task Reselect_FirstReleaseTriggeredSelectionDoesNotResetTheDestinationStack()
    {
        // Arrange
        var main = EagerSection();
        var other = new ShellSection
        {
            Id = "other",
            Content = new ContentPage { Content = "other root" },
            PageTransition = null,
            ResetOnReselect = true
        };
        await using var fixture = new Fixture(main, other);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("other details"));
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded main", CanLeaveAsync: static _ => ValueTask.FromResult(true)))));
        fixture.Window.UpdateLayout();
        var tab = fixture.Shell.ContainerFromIndex(1)!;
        tab.SetValue(InputElement.IsHoldWithMouseEnabledProperty, true);
        var position = tab.TranslatePoint(new Point(tab.Bounds.Width / 2, tab.Bounds.Height / 2), fixture.Window)!.Value;

        // Act
        fixture.Window.MouseDown(position, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        var selectedBeforeRelease = fixture.Shell.SelectedSection;
        fixture.Window.MouseUp(position, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        // Assert
        selectedBeforeRelease.Should().BeSameAs(main);
        fixture.Shell.SelectedSection.Should().BeSameAs(other);
        other.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task Reselect_ResetRespectsLeaveGuard()
    {
        // Arrange
        var section = EagerSection();
        section.ResetOnReselect = true;
        var command = new CountingCommand();
        section.ReselectCommand = command;
        await using var fixture = new Fixture(section);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded editor", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        // Act
        fixture.Shell.SelectItemCommand.Execute(section);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("guarded editor");
        command.Parameters.Should().BeEmpty();
    }

    private static ShellSection EagerSection() => new()
    {
        Id = "main",
        Header = "Main",
        Content = new ContentPage { Content = "main root" },
        PageTransition = null
    };

    private sealed class Fixture : IAsyncDisposable
    {
        public Fixture(params ShellSection[] sections)
        {
            Shell = new AppShell { Session = Session };
            foreach (var section in sections)
            {
                Shell.Items.Add(section);
            }

            Shell.SelectedIndex = 0;
            Window = new Window { Width = 480, Height = 400, Content = Shell };
            Window.Styles.Add(new FluentTheme());
            Shell.Theme = Window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            Window.Show();
        }

        public AppShellSession Session { get; } = new();
        public AppShell Shell { get; }
        public Window Window { get; }

        public async ValueTask DisposeAsync()
        {
            Window.Close();
            await Session.DisposeAsync();
        }
    }

    private sealed class CountingCommand : ICommand
    {
        public List<object?> Parameters { get; } = [];

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => Parameters.Add(parameter);
    }

    private sealed class TrackingLifetime : IAsyncDisposable
    {
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool Released => _released.Task.IsCompleted;
        public Task ReleasedTask => _released.Task;

        public ValueTask DisposeAsync()
        {
            _released.TrySetResult();
            return ValueTask.CompletedTask;
        }
    }
}
