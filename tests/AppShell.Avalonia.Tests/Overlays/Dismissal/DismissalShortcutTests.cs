namespace AppShell.Avalonia.Tests.Overlays.Dismissal;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Tests.Overlays.Dismissal.Support;

public sealed class DismissalShortcutTests
{
    [AvaloniaFact]
    public async Task ModifiedEscape_RequiresAnExplicitShortcut()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        fixture.Shell.BottomSheets.DismissGestures.Add(KeyGesture.Parse("Shift+Escape"));
        var shown = fixture.Show(ModalPresentation.BottomSheet);
        await fixture.LayoutAsync();
        fixture.Shell.BottomSheets.DismissOn = ModalDismissal.Escape;

        // Act
        fixture.Key(Key.Escape, KeyModifiers.Shift);
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Should().BeEmpty();
        shown.IsCompleted.Should().BeFalse();
        fixture.Shell.BottomSheets.DismissOn = ModalDismissal.Shortcut;
        fixture.Key(Key.Escape, KeyModifiers.Shift);
        await fixture.LayoutAsync();
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Shortcut);
    }

    [AvaloniaFact]
    public async Task ReplacingShellOptions_UpdatesTheActiveForm()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        var shown = fixture.Show(ModalPresentation.Dialog);
        await fixture.LayoutAsync();

        // Act
        fixture.Shell.Dialogs = new ModalOptions { DismissOn = ModalDismissal.None };
        fixture.Key(Key.Escape);
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Should().BeEmpty();
        fixture.Host.Dialog!.ShowCloseButton.Should().BeFalse();
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Dialog_EscapeHandledByEditor_DoesNotDismissTheForm()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        var shown = fixture.Show(ModalPresentation.Dialog);
        await fixture.LayoutAsync();
        var handled = false;
        fixture.Editor.KeyDown += (_, args) =>
        {
            args.Handled = true;
            handled = true;
        };

        // Act
        fixture.Key(Key.Escape);
        await fixture.LayoutAsync();

        // Assert
        handled.Should().BeTrue();
        fixture.Triggers.Should().BeEmpty();
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CachedDismissCommand_DoesNotCloseTheNextDialog()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        fixture.Allow = true;
        var first = fixture.Show(ModalPresentation.Dialog);
        await fixture.LayoutAsync();
        var command = Modal.GetDismissCommand(fixture.Editor)!;
        command.Execute(null);
        await fixture.ExpectClosedAsync(first);
        var next = fixture.Show(ModalPresentation.Dialog);
        await fixture.LayoutAsync();

        // Act
        command.Execute(null);
        await fixture.LayoutAsync();

        // Assert
        next.IsCompleted.Should().BeFalse();
        fixture.Host.HasDialog.Should().BeTrue();
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Command);
    }
}
