namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Windows.Support;

public sealed class SingleOwnerTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task DirectFactory_OtherWindowWaitingForGuard_CannotTakeTheSamePage()
    {
        // Arrange
        await using var first = new PageScopeNavigationFixture();
        await using var second = new PageScopeNavigationFixture();
        using var timeout = new CancellationTokenSource(_timeout);
        var token = timeout.Token;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var page = new SharedEditorPage(new SharedEditorViewModel());
        var target = ShellPageTarget.Create(_ => new object(), _ => page);
        var guard = new ShellPageContent("draft", CanLeaveAsync: async ct =>
        {
            started.TrySetResult();
            return await release.Task.WaitAsync(ct);
        });
        await first.Session.Navigation.PushAsync(guard, token).WaitAsync(token);
        var pending = first.Session.Navigation.PushAsync(target, token);
        await started.Task.WaitAsync(token);

        // Act
        var other = await second.Session.Navigation.PushAsync(target, token).WaitAsync(token);
        release.SetResult(true);
        var original = await pending.WaitAsync(token);

        // Assert
        other.Should().Be(NavigationResult.Rejected);
        original.Should().Be(NavigationResult.Completed);
        first.Section.CurrentPage.Should().BeSameAs(page);
        page.IsDisposed.Should().BeFalse();
    }

    [AvaloniaFact]
    public void LazyRoot_UnsafePreparedLifetime_RejectsBeforeAssigningRequest()
    {
        // Arrange
        var section = new global::AppShell.Avalonia.Controls.Sections.ShellSection();
        var resource = new WindowResource();
        var request = new ShellPageRequest(new ShellPageContent("root", Lifetime: resource))
        {
            Options = PageOptions.JoinDuplicates(1)
        };

        // Act
        Action assign = () => section.RootPageRequest = request;

        // Assert
        assign.Should().Throw<ArgumentException>();
        section.RootPageRequest.Should().BeNull();
        resource.Disposals.Should().Be(0);
    }


    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SuppliedPage_AlreadyInThisStack_RejectsWithoutCallingNativePush(bool deferred)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var root = f.Section.CurrentPage!;
        await nav.PushAsync(new ShellPageRequest("detail")).WaitAsync(_timeout);
        var original = nav.Current;
        var duplicate = deferred
            ? new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(root)))
            : new ShellPageRequest(root);

        // Act
        var result = await nav.PushAsync(duplicate).WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        nav.Current.Should().BeSameAs(original);
        f.Section.StackDepth.Should().Be(2);
        f.Section.NavigationStack[0].Should().BeSameAs(root);
    }


    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PreparedLifetime_OpeningMaySkipCreation_RejectsBeforeClaim(bool join)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var resource = new WindowResource();
        var nav = f.Session.Navigation;
        var original = nav.Current;
        var content = new ShellPageContent("owned", Lifetime: resource);
        var request = new ShellPageRequest(content)
        {
            Options = join ? PageOptions.JoinDuplicates(5) : PageOptions.ReuseExisting(5)
        };

        // Act
        Func<Task> open = () => nav.PushAsync(request).WaitAsync(_timeout);

        // Assert
        await open.Should().ThrowAsync<ArgumentException>();
        nav.Current.Should().BeSameAs(original);
        resource.Disposals.Should().Be(0);
        (await nav.PushAsync(content).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        await nav.GoBackAsync().WaitAsync(_timeout);
        await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        resource.Disposals.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task FactoryLifetime_Reuse_SkipsUnusedCreationAndReleasesOnce()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var resources = new List<WindowResource>();
        var request = new ShellPageRequest(_ =>
        {
            var resource = new WindowResource();
            resources.Add(resource);
            return ValueTask.FromResult(new ShellPageContent("owned", Lifetime: resource));
        }) { Options = PageOptions.ReuseExisting(9) };

        // Act
        var first = await nav.PushAsync(request).WaitAsync(_timeout);
        var next = await nav.PushAsync(request).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);

        // Assert
        first.Should().Be(NavigationResult.Completed);
        next.Should().Be(NavigationResult.Completed);
        resources.Should().ContainSingle().Which.Disposals.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DirectFactory_OwnedPage_ReleasesOnlyNewViewModel(bool sameWindow)
    {
        // Arrange
        await using var first = new PageScopeNavigationFixture();
        await using var second = new PageScopeNavigationFixture();
        var owner = first.Session.Navigation;
        var other = sameWindow ? first.Session : second.Session;
        var page = new SharedEditorPage(new SharedEditorViewModel());
        var viewModel = new WindowResource();
        var target = ShellPageTarget.Create(_ => new object(), _ => page);
        var retry = ShellPageTarget<int>.Create((_, _) => viewModel, _ => page);
        (await owner.PushAsync(target).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);

        // Act
        var status = await other.Navigation.PushAsync(retry, 1).WaitAsync(_timeout);
        await other.WhenPagesReleasedAsync().WaitAsync(_timeout);

        // Assert
        status.Should().Be(NavigationResult.Rejected);
        first.Section.CurrentPage.Should().BeSameAs(page);
        page.IsDisposed.Should().BeFalse();
        viewModel.Disposals.Should().Be(1);
        await owner.GoBackAsync().WaitAsync(_timeout);
        await first.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        page.IsDisposed.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RejectedDuplicate_DoesNotReleaseLiveResource(bool samePage)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var resource = new WindowResource();
        object content = samePage ? new ContentPage() : "shared";
        var request = new ShellPageRequest(new ShellPageContent(content, Lifetime: resource));
        await f.Session.Navigation.PushAsync(request).WaitAsync(_timeout);
        var current = f.Section.CurrentPage;

        // Act
        var result = samePage
            ? await f.Session.Navigation.ReplaceAsync(request).WaitAsync(_timeout)
            : await f.Session.Navigation.PushAsync(new ShellPageContent(content, Lifetime: resource))
                .WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        f.Section.CurrentPage.Should().BeSameAs(current);
        resource.Disposals.Should().Be(0);
        await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout);
        await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        resource.Disposals.Should().Be(1);
        (await f.Session.Navigation.PushAsync(request).WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        resource.Disposals.Should().Be(1);
    }
}
