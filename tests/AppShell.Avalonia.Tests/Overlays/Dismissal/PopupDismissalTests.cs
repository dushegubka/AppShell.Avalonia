namespace AppShell.Avalonia.Tests.Overlays.Dismissal;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Tests.Overlays.Dismissal.Support;

public sealed class PopupDismissalTests
{
    [AvaloniaFact]
    public async Task Popup_UsesOwnDefaultsAndAwaitsGuard()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        var anchor = new PopupAnchorId("test");
        AppShellOverlayHost.SetPopupAnchor(fixture.Shell, anchor);
        fixture.Shell.Popups.DismissOn = ModalDismissal.Escape;
        var shown = fixture.Session.Popups.ShowAsync<int, string>(anchor, 1, fixture.CreateEditor);
        await fixture.LayoutAsync();

        // Act
        await fixture.Session.Navigation.GoBackAsync();
        fixture.Key(Key.Escape);
        await fixture.LayoutAsync();

        // Assert
        shown.IsCompleted.Should().BeFalse();
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Escape);
        fixture.Allow = true;
        fixture.Key(Key.Escape);
        await fixture.ExpectClosedAsync(shown);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PopupTemplate_FormCanOverrideTheDefaultAndExposeACommand(bool customTemplate)
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        var anchor = new PopupAnchorId("test");
        AppShellOverlayHost.SetPopupAnchor(fixture.Shell, anchor);
        if (customTemplate)
        {
            fixture.Host.PopupTemplate = new FuncDataTemplate<OverlayPresentation>((presentation, _) =>
            {
                var owner = new Decorator();
                AppShellOverlayHost.SetPresentationContent(owner, presentation);
                return owner;
            });
        }

        var editor = fixture.Editor;
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<EditorViewModel>((_, _) =>
        {
            Modal.SetDismissOn(editor, ModalDismissal.None);
            return editor;
        }));
        var shown = fixture.Session.Popups.ShowAsync<int, string>(anchor, 1, static _ => new EditorViewModel());
        await fixture.LayoutAsync();

        // Act
        await fixture.Session.Navigation.GoBackAsync();
        await fixture.LayoutAsync();

        // Assert
        shown.IsCompleted.Should().BeFalse();
        fixture.Editor.IsAttachedToVisualTree().Should().BeTrue();
        Modal.GetDismissCommand(fixture.Editor)!.Execute(null);
        await fixture.ExpectClosedAsync(shown);
    }

    [AvaloniaFact]
    public async Task Popup_ConfirmationNotifiesHostAndRestoresTheEditorOnRefusal()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        var anchor = new PopupAnchorId("test");
        AppShellOverlayHost.SetPopupAnchor(fixture.Shell, anchor);
        var notified = false;
        fixture.Host.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShellOverlayHost.HasModalProperty && change.NewValue is true)
            {
                notified = true;
            }
        };
        var shown = fixture.Session.Popups.ShowAsync<int, string>(anchor, 1, context =>
        {
            context.Dismissal!.CanDismissAsync = async request => await request.ConfirmAsync("Discard?");
            return fixture.Editor;
        });
        await fixture.LayoutAsync();

        // Act
        fixture.Key(Key.Escape);
        await fixture.LayoutAsync();

        // Assert
        notified.Should().BeTrue();
        var prompt = fixture.Host.Dialog!.Content.Should().BeOfType<ConfirmationPrompt>().Which;
        prompt.CancelCommand.Execute(null);
        await fixture.LayoutAsync();
        fixture.Editor.IsAttachedToVisualTree().Should().BeTrue();
        fixture.Host.Dialog.Should().BeNull();
        shown.IsCompleted.Should().BeFalse();
    }
}
