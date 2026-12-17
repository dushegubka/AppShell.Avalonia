namespace AppShell.Avalonia.Tests.Lifecycle;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class LifecycleFailureTests
{
    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task Failure_ThrowingObserver_PreservesOriginalErrorForNextSubscriber(bool local, bool failsToFormat)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var failure = new FormatException();
        var operation = LifecycleOperation.Create(_ => Task.FromException(failure));
        Exception callbackError = failsToFormat ? new UnformattableException() : new InvalidOperationException();
        if (local)
        {
            operation.OnError(_ => throw callbackError);
        }
        else
        {
            life.Failed += (_, _) => throw callbackError;
        }

        var received = new List<Exception>();
        life.Failed += (_, error) => received.Add(error);
        life.Add(operation);

        // Act
        AppShell.SetLifecycle(f.Section, life);

        // Assert
        operation.Error.Should().BeSameAs(failure);
        received.Should().ContainSingle().Which.Should().BeSameAs(failure);
    }
}
