namespace AppShell.Avalonia.Tests.Navigation.State;

using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Sections;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.State;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class RestoreOutcomeTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Restore_IncompatibleChild_ReportsProblemBeforeOpeningParent(bool wrongVersion)
    {
        // Arrange
        var child = Entry(wrongVersion ? 2 : 1) with { RestoreKey = wrongVersion ? "order" : "missing" };
        var snapshot = Snapshot(WithChild(child));
        await using var window = CreateWindow();

        // Act
        var result = await window.Session.RestoreAsync(snapshot, new IdentityCodec()).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.UnknownPage);
        result.VersionMismatch.Should().Be(wrongVersion);
        result.HasChanges.Should().BeFalse();
        result.IsPartial.Should().BeFalse();
        result.FailedSection.GetValueOrDefault().Value.Should().Be("main");
        result.FailedRegion.Should().Be("details");
        result.FailedKey.Should().Be(child.RestoreKey);
        window.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Restore_MissingRegionAfterPush_ReportsPartialAndAllowsRetryInFreshWindow()
    {
        // Arrange
        await using var window = CreateWindow();
        var codec = new IdentityCodec();
        var snapshot = Snapshot(WithChild(Entry()));

        // Act
        var result = await window.Session.RestoreAsync(snapshot, codec).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.HostUnavailable);
        result.HasChanges.Should().BeTrue();
        result.IsPartial.Should().BeTrue();
        result.FailedSection.GetValueOrDefault().Value.Should().Be("main");
        result.FailedRegion.Should().Be("details");
        window.Section.StackDepth.Should().Be(2);

        await using var fresh = CreateWindow();
        var retry = await fresh.Session.RestoreAsync(Snapshot(Entry()), codec).WaitAsync(_timeout);
        retry.Status.Should().Be(NavigationResult.Completed);
        retry.IsPartial.Should().BeFalse();
        retry.HasChanges.Should().BeTrue();
        retry.FailedSection.Should().BeNull();
        retry.FailedRegion.Should().BeNull();
        retry.FailedKey.Should().BeNull();
        fresh.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Restore_FactoryThrowsAfterFirstPush_ReportsExceptionAndCommittedState()
    {
        // Arrange
        await using var window = CreateWindow();
        var failed = ShellPageTarget.Create<object>(_ => throw new InvalidOperationException(), _ => new ContentPage())
            .WithRestoration("broken");
        window.Session.RegisterForRestore(failed);
        var snapshot = Snapshot(Entry(), Entry() with { RestoreKey = "broken" });

        // Act
        var result = await window.Session.RestoreAsync(snapshot, new IdentityCodec()).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Rejected);
        result.Error.Should().BeOfType<InvalidOperationException>();
        result.IsPartial.Should().BeTrue();
        result.FailedKey.Should().Be("broken");
        window.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Restore_CancelAfterFirstPush_ReportsCommittedState()
    {
        // Arrange
        await using var window = CreateWindow();
        using var cancellation = new CancellationTokenSource();
        var source = cancellation;
        window.Section.Pushed += Cancel;
        void Cancel(object? sender, NavigationEventArgs args) => source.Cancel();
        var snapshot = Snapshot(Entry(), Entry());

        // Act
        var result = await window.Session.RestoreAsync(snapshot, new IdentityCodec(), source.Token).WaitAsync(_timeout);
        window.Section.Pushed -= Cancel;

        // Assert
        result.IsPartial.Should().BeTrue();
        result.Error.Should().BeAssignableTo<OperationCanceledException>();
        window.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Restore_DisabledLastSection_RejectsBeforeEarlierSectionChanges()
    {
        // Arrange
        await using var window = CreateWindow();
        TabbedPage.SetIsTabEnabled(window.OtherSection, false);
        var main = Snapshot(Entry()).Sections["main"];
        var snapshot = new NavigationState<object>(new ShellSectionId("other"),
            new Dictionary<string, IReadOnlyList<PageState<object>>> { ["main"] = main, ["other"] = main });

        // Act
        var result = await window.Session.RestoreAsync(snapshot, new IdentityCodec()).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Rejected);
        result.FailedSection.Should().Be(new ShellSectionId("other"));
        result.HasChanges.Should().BeFalse();
        window.Section.StackDepth.Should().Be(1);
        window.OtherSection.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Restore_GuardRefusesFirstPush_LeavesOriginalRoot()
    {
        // Arrange
        await using var window = CreateWindow();
        var root = window.Section.CurrentPage!;
        AppShell.SetCanLeaveCommand(root, new SectionLeaveCommand(request => request.Deny()));

        // Act
        var result = await window.Session.RestoreAsync(Snapshot(Entry()), new IdentityCodec()).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Rejected);
        result.HasChanges.Should().BeFalse();
        result.FailedKey.Should().Be("order");
        window.Section.CurrentPage.Should().BeSameAs(root);
    }

    [AvaloniaFact]
    public async Task Restore_CallbackThrowsAfterCommit_ReportsChangeEvenOnFirstPage()
    {
        // Arrange
        await using var window = CreateWindow();
        window.Section.Pushed += (_, _) => throw new InvalidOperationException();

        // Act
        var result = await window.Session.RestoreAsync(Snapshot(Entry()), new IdentityCodec()).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Rejected);
        result.Error.Should().BeOfType<InvalidOperationException>();
        result.IsPartial.Should().BeTrue();
        window.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Restore_GuardRefusesSectionWithProvisionalSelection_DoesNotReportACommit()
    {
        // Arrange
        await using var window = CreateWindow();
        var shell = window.Shell;
        var root = window.Section.CurrentPage!;
        AppShell.SetCanLeaveCommand(root, new SectionLeaveCommand(request =>
        {
            shell.SelectedIndex = 1;
            request.Deny();
        }));
        var snapshot = new NavigationState<object>(new ShellSectionId("other"),
            new Dictionary<string, IReadOnlyList<PageState<object>>> { ["other"] = [] });

        // Act
        var result = await window.Session.RestoreAsync(snapshot, new IdentityCodec()).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Rejected);
        result.HasChanges.Should().BeFalse();
        shell.ActiveItem.Should().BeSameAs(window.Section);
    }

    private static PageScopeNavigationFixture CreateWindow()
    {
        var window = new PageScopeNavigationFixture();
        window.Session.RegisterForRestore(ShellPageTarget.Create<object>(_ => new object(), _ => new ContentPage())
            .WithRestoration("order"));
        return window;
    }

    private static PageState<object> Entry(int version = 1) => new("order", version, null, null);

    private static PageState<object> WithChild(PageState<object> child) =>
        Entry() with { Regions = new Dictionary<string, IReadOnlyList<PageState<object>>> { ["details"] = [child] } };

    private static NavigationState<object> Snapshot(params PageState<object>[] pages) =>
        new(null, new Dictionary<string, IReadOnlyList<PageState<object>>>
        {
            ["main"] = [new PageState<object>(null, 1, null, null), .. pages]
        });
}
