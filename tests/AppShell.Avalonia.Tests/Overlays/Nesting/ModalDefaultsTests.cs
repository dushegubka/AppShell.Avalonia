namespace AppShell.Avalonia.Tests.Overlays.Nesting;

using AwesomeAssertions;
using Support;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Dismissal.Support;

public sealed class ModalDefaultsTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task Presentation_DefaultIsLocalToWindow_AndAdaptsWithoutRecreatingTheForm()
    {
        // Arrange
        var policy = new ModalPresentation.Adaptive(670, ModalPlacement.BottomSheet, ModalPlacement.Dialog);
        await using var a = new ModalDismissalFixture(new AppShellSession { DefaultModalPresentation = policy });
        await using var b = new ModalDismissalFixture();
        a.Window.Width = b.Window.Width = 560;
        await a.LayoutAsync();
        await b.LayoutAsync();

        // Act
        var first = a.Session.Modals.ShowAsync<int, string>(5, a.CreateEditor);
        var second = b.Session.Modals.ShowAsync<int, string>(8, b.CreateEditor);
        await a.LayoutAsync();
        await b.LayoutAsync();

        // Assert
        a.Host.BottomSheet!.Content.Should().BeSameAs(a.Editor);
        b.Host.Dialog!.Content.Should().BeSameAs(b.Editor);
        a.Window.Width = 670;
        await a.LayoutAsync();
        a.Host.Dialog!.Content.Should().BeSameAs(a.Editor);
        a.Context!.Complete("a");
        b.Context!.Complete("b");
        (await first.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("a"));
        (await second.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("b"));
    }

    [AvaloniaFact]
    public async Task Child_InheritsSessionPolicy_ExplicitParentKeepsItsOwnPresentation()
    {
        // Arrange
        var session = new AppShellSession { DefaultModalPresentation = ModalPresentation.BottomSheet };
        await using var f = new ModalDismissalFixture(session);
        var parent = f.Show(ModalPresentation.Dialog);
        await f.LayoutAsync();
        var view = new Button();

        // Act
        var child = f.Context!.ShowChildAsync<int, bool>(2, _ => view);
        await f.LayoutAsync();

        // Assert
        f.Host.BottomSheet!.Content.Should().BeSameAs(view);
        parent.IsCompleted.Should().BeFalse();
        child.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RegisteredForm_OmittedModeUsesWindowDefaultAndReleasesScope()
    {
        // Arrange
        await using var f = new NestedModalFixture(ModalPresentation.BottomSheet);

        // Act
        var shown = f.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 42);
        var picker = await f.ReadPickerAsync();
        await f.LayoutAsync();

        // Assert
        f.Host.BottomSheet.Should().NotBeNull();
        picker.Accept();
        (await shown.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("42"));
        picker.Dependency.IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public void InvalidThreshold_RejectedDuringConfiguration()
    {
        // Arrange
        var mode = new ModalPresentation.Adaptive(0, ModalPlacement.BottomSheet, ModalPlacement.Dialog);

        // Act
        Action configure = () => _ = new AppShellSession { DefaultModalPresentation = mode };

        // Assert
        configure.Should().Throw<ArgumentOutOfRangeException>();
    }
}
