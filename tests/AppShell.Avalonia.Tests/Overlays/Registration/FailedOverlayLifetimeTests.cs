namespace AppShell.Avalonia.Tests.Overlays.Registration;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class FailedOverlayLifetimeTests
{
    [AvaloniaFact]
    public async Task Show_FactoryThrowsAndCallerKeepsContext_ReleasesHost()
    {
        // Arrange
        var probe = new CollectionProbe();

        // Act
        var retained = await FailOpeningAsync(probe).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        retained.Input.Should().Be(42);
        retained.Cancel();
    }

    private static async Task<OverlayContext<int, bool>> FailOpeningAsync(CollectionProbe probe)
    {
        await using var fixture = new LifetimeWindow();
        probe.Watch(fixture.Host);
        probe.Watch(fixture.Window);
        OverlayContext<int, bool>? captured = null;
        var failure = new InvalidOperationException();
        var operation = fixture.Session.Dialogs.ShowAsync<int, bool>(42, context =>
        {
            captured = context;
            throw failure;
        });

        var action = async () => await operation;
        (await action.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(failure);
        fixture.Host.HasDialog.Should().BeFalse();
        captured.Should().NotBeNull();
        return captured!;
    }
}
