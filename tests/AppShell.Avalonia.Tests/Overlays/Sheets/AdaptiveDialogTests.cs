namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class AdaptiveDialogTests
{
    [AvaloniaFact]
    public async Task AdaptiveDialog_OnResize_MovesSameEditorAndKeepsItsResult()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var input = new Filters("initial", false);
        var wanted = new Filters("final", true);
        OverlayContext<Filters, Filters>? context = null;
        var creations = 0;
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<Filters>(static viewModel => viewModel is not null,
            static (viewModel, _) => new TextBox { Text = viewModel!.Query }));
        var result = fixture.Session.Modals.ShowAsync<Filters, Filters>(input, request =>
        {
            creations++;
            context = request;
            return request.Input;
        }, new ModalPresentation.Adaptive(650, ModalPlacement.BottomSheet, ModalPlacement.Dialog));
        await fixture.LayoutAsync();
        var editor = fixture.Drawer.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(control => control.IsEffectivelyVisible).Which;
        editor.Text = "draft";

        // Act
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();

        // Assert
        fixture.Host.Dialog?.Content.Should().BeSameAs(input);
        fixture.Host.BottomSheet.Should().BeNull();
        fixture.Host.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(control => control.IsEffectivelyVisible).Which.Should().BeSameAs(editor);
        editor.Text.Should().Be("draft");
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(editor);
        result.IsCompleted.Should().BeFalse();

        // Act
        fixture.Window.Width = 480;
        await fixture.LayoutAsync();

        // Assert
        fixture.Host.BottomSheet?.Content.Should().BeSameAs(input);
        fixture.Drawer.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(control => control.IsEffectivelyVisible).Which.Should().BeSameAs(editor);
        editor.Text.Should().Be("draft");
        creations.Should().Be(1);

        // Act
        context!.Complete(wanted);

        // Assert
        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<Filters>.Completed(wanted));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ModalPresentation_UsesExplicitModeAndTheConfiguredSidesOfTheBreakpoint(bool adaptive)
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var presentation = adaptive
            ? new ModalPresentation.Adaptive(650, ModalPlacement.Dialog, ModalPlacement.BottomSheet)
            : ModalPresentation.Dialog;
        var editor = new TextBox { Text = "initial" };
        var result = fixture.Session.Modals.ShowAsync<string, string>("draft", _ => editor, presentation);
        await fixture.LayoutAsync();
        fixture.Host.Dialog?.Content.Should().BeSameAs(editor);

        // Act
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();

        // Assert
        var visibleModal = adaptive ? fixture.Host.BottomSheet : fixture.Host.Dialog;
        visibleModal?.Content.Should().BeSameAs(editor);
        result.IsCompleted.Should().BeFalse();
    }
}
