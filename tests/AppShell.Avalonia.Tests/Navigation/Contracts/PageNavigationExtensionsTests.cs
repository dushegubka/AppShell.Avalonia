namespace AppShell.Avalonia.Tests.Navigation.Contracts;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;

public sealed class PageNavigationExtensionsTests
{
    [Fact]
    public async Task MinimalNavigator_WithoutRegistry_UsesPreparedViewModelAndRejectsUnknownTypes()
    {
        // Arrange
        var recorder = new RecordingPageNavigator();
        IPageNavigator nav = recorder;
        var viewModel = new object();
        var token = TestContext.Current.CancellationToken;
        var timeout = TimeSpan.FromSeconds(5);

        // Act
        var fromViewModel = nav.PushViewModelAsync(viewModel, token);
        var unknown = await nav.PushViewModelAsync<object>(token).WaitAsync(timeout, token);
        var cancelled = nav.PushAsync<global::Avalonia.Controls.ContentPage>(new CancellationToken(true));

        // Assert
        fromViewModel.Should().BeSameAs(recorder.Outcome);
        recorder.Calls.Should().ContainSingle().Which.Token.Should().Be(token);
        unknown.Should().Be(NavigationResult.UnknownPage);
        cancelled.IsCanceled.Should().BeTrue();
    }

    [Fact]
    public void PositionalToken_WithoutOptions_ForwardsTargetInputTokenAndOriginalTask()
    {
        // Arrange
        var recorder = new RecordingPageNavigator();
        IPageNavigator pages = recorder;
        var token = new CancellationToken(canceled: true);
        var address = ShellPageTarget.ForRegistration<object>();
        var target = AppShellPages.RegionMessage;

        // Act
        var calls = new[]
        {
            pages.PushAsync(address, token),
            pages.ReplaceAsync(address, token),
            pages.ReplaceStackAsync(address, token),
            pages.PushAsync(target, 42, token),
            pages.ReplaceAsync(target, 42, token),
            pages.ReplaceStackAsync(target, 42, token)
        };

        // Assert
        calls.Should().OnlyContain(call => ReferenceEquals(call, recorder.Outcome));
        recorder.Calls.Should().Equal(
            (PageOperation.Push, address, null, null, token),
            (PageOperation.Replace, address, null, null, token),
            (PageOperation.ReplaceStack, address, null, null, token),
            (PageOperation.Push, target, 42, null, token),
            (PageOperation.Replace, target, 42, null, token),
            (PageOperation.ReplaceStack, target, 42, null, token));
    }

    [Fact]
    public void Dispatch_AllPageOverloads_PreserveOperationArgumentsAndOriginalTask()
    {
        // Arrange
        var recorder = new RecordingPageNavigator();
        IPageNavigator pages = recorder;
        var token = TestContext.Current.CancellationToken;
        var options = PageOptions.JoinDuplicates(5);
        var page = new ShellPageRequest("detail") { Options = options };
        var address = ShellPageTarget.ForRegistration<object>();
        var target = AppShellPages.RegionMessage;
        PageOperation[] operations = [PageOperation.Push, PageOperation.Replace, PageOperation.ReplaceStack];

        // Act
        var calls = new[]
        {
            pages.PushAsync(page, token),
            pages.ReplaceAsync(page, token),
            pages.ReplaceStackAsync(page, token),
            pages.PushAsync(address, options, token),
            pages.ReplaceAsync(address, options, token),
            pages.ReplaceStackAsync(address, options, token),
            pages.PushAsync(target, 42, options, token),
            pages.ReplaceAsync(target, 42, options, token),
            pages.ReplaceStackAsync(target, 42, options, token)
        };

        // Assert
        calls.Should().OnlyContain(call => ReferenceEquals(call, recorder.Outcome));
        recorder.Calls.Should().HaveCount(9);
        for (var index = 0; index < recorder.Calls.Count; index++)
        {
            var call = recorder.Calls[index];
            call.Operation.Should().Be(operations[index % 3]);
            call.Token.Should().Be(token);
            call.Options.Should().BeSameAs(options);
            object expected = index < 3 ? page : index < 6 ? address : target;
            call.Target.Should().BeSameAs(expected);
            call.Input.Should().Be(index < 6 ? null : 42);
        }
    }
}
