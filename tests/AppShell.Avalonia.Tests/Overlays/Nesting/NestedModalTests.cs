namespace AppShell.Avalonia.Tests.Overlays.Nesting;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Nesting.Support;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;

public sealed class NestedModalTests
{
    [AvaloniaFact]
    public async Task RegisteredChildAndSheet_PositionalCancellationDoesNotPresentViews()
    {
        await using var fixture = new NestedModalFixture();
        var parent = await fixture.OpenParentAsync(ModalPresentation.Dialog);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        var child = await parent.Context.ShowChildAsync(AppShellOverlays.NumberPicker, 42,
            ModalPresentation.Dialog, source.Token).WaitAsync(NestedModalFixture.Timeout);
        var sheet = await fixture.Session.BottomSheets.ShowAsync(AppShellOverlays.NumberPicker, 42, source.Token)
            .WaitAsync(NestedModalFixture.Timeout);

        child.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Cancelled));
        sheet.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Cancelled));
        fixture.Probe.Opened.Reader.TryRead(out _).Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().BeSameAs(parent.Editor);
        fixture.Host.BottomSheet.Should().BeNull();
    }

    [AvaloniaTheory]
    [InlineData(ParentModalVisibility.Hide)]
    [InlineData(ParentModalVisibility.KeepVisible)]
    public async Task ChildDialog_ReturnsTypedResultAndRestoresParentBeforeTheQueue(ParentModalVisibility visibility)
    {
        // Arrange
        await using var fixture = new NestedModalFixture();
        var parent = await fixture.OpenParentAsync(ModalPresentation.Dialog);
        await fixture.LayoutAsync();
        parent.Editor.Text = "draft";
        parent.Editor.Focus().Should().BeTrue();
        var queued = fixture.Session.Dialogs.ShowAsync<int, string>(3, static _ => "queued");

        // Act
        var child = parent.Context.ShowChildAsync(
            AppShellOverlays.NumberPicker, 42, ModalPresentation.Dialog, visibility);
        var picker = await fixture.ReadPickerAsync();
        await fixture.LayoutAsync();

        // Assert
        picker.Input.Should().Be(42);
        picker.Dependency.IsDisposed.Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().BeOfType<NumberPickerView>();
        (parent.Editor.IsAttachedToVisualTree() && parent.Editor.IsEffectivelyVisible)
            .Should().Be(visibility == ParentModalVisibility.KeepVisible);
        parent.Editor.Focus().Should().BeFalse();
        queued.IsCompleted.Should().BeFalse();

        picker.Accept();
        (await child.WaitAsync(NestedModalFixture.Timeout)).Should().Be(new OverlayResult<string>.Completed("42"));
        await fixture.LayoutAsync();

        picker.Dependency.IsDisposed.Should().BeTrue();
        parent.Pending.IsCompleted.Should().BeFalse();
        queued.IsCompleted.Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().BeSameAs(parent.Editor);
        parent.Editor.Text.Should().Be("draft");
        parent.Editor.IsFocused.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ChildSheet_BackDismissesOnlyTheChildAndRestoresParentSheet()
    {
        // Arrange
        await using var fixture = new NestedModalFixture();
        var parent = await fixture.OpenParentAsync(ModalPresentation.BottomSheet);
        await fixture.LayoutAsync();
        parent.Editor.Text = "draft";
        var child = parent.Context.ShowChildAsync(AppShellOverlays.NumberPicker, 42, ModalPresentation.BottomSheet);
        var picker = await fixture.ReadPickerAsync();
        await fixture.LayoutAsync();

        // Act
        var back = await fixture.Session.Navigation.GoBackAsync();

        // Assert
        back.Should().Be(NavigationResult.Completed);
        (await child.WaitAsync(NestedModalFixture.Timeout)).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        await fixture.LayoutAsync();

        picker.Dependency.IsDisposed.Should().BeTrue();
        parent.Pending.IsCompleted.Should().BeFalse();
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(parent.Editor);
        parent.Editor.Text.Should().Be("draft");
    }

    [AvaloniaFact]
    public async Task ClosingParent_ClosesTheChildAndReleasesItsDependencies()
    {
        // Arrange
        await using var fixture = new NestedModalFixture();
        var parent = await fixture.OpenParentAsync(ModalPresentation.Dialog);
        await fixture.LayoutAsync();
        var child = parent.Context.ShowChildAsync(AppShellOverlays.NumberPicker, 42, ModalPresentation.Dialog);
        var picker = await fixture.ReadPickerAsync();
        await fixture.LayoutAsync();
        var grandchild = picker.Context.ShowChildAsync(
            AppShellOverlays.NumberPicker, 84, ModalPresentation.Dialog, ParentModalVisibility.KeepVisible);
        var secondPicker = await fixture.ReadPickerAsync();
        await fixture.LayoutAsync();
        var queued = fixture.Session.Dialogs.ShowAsync<int, string>(3, static _ => "queued");

        // Act
        parent.Context.Complete("saved");

        // Assert
        (await parent.Pending.WaitAsync(NestedModalFixture.Timeout)).Should()
            .Be(new OverlayResult<string>.Completed("saved"));
        (await child.WaitAsync(NestedModalFixture.Timeout)).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.OwnerClosed));
        (await grandchild.WaitAsync(NestedModalFixture.Timeout)).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.OwnerClosed));
        picker.Dependency.IsDisposed.Should().BeTrue();
        secondPicker.Dependency.IsDisposed.Should().BeTrue();
        fixture.Host.Dialog!.Content.Should().Be("queued");
        queued.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ChildModal_RejectsUnsupportedVisibilityBeforeResolvingItsViewModel()
    {
        // Arrange
        await using var fixture = new NestedModalFixture();
        var parent = await fixture.OpenParentAsync(ModalPresentation.Dialog);
        await fixture.LayoutAsync();

        // Act
        var result = await parent.Context.ShowChildAsync(AppShellOverlays.NumberPicker, 42,
            ModalPresentation.BottomSheet, ParentModalVisibility.KeepVisible).WaitAsync(NestedModalFixture.Timeout);

        // Assert
        result.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.UnsupportedPresentation));
        fixture.Probe.Opened.Reader.TryRead(out _).Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().BeSameAs(parent.Editor);
        parent.Pending.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(ParentModalVisibility.Hide)]
    [InlineData(ParentModalVisibility.KeepVisible)]
    public async Task TemplatedParent_KeepsTheSameEditorAcrossChildModal(ParentModalVisibility visibility)
    {
        // Arrange
        await using var fixture = new NestedModalFixture();
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<ParentDraft>(
            static draft => draft is not null,
            static (draft, _) => new TextBox { Text = draft!.Text }));
        var opened = new TaskCompletionSource<OverlayContext<int, string>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var parent = fixture.Session.Modals.ShowAsync<int, string>(1, context =>
        {
            opened.SetResult(context);
            return new ParentDraft("initial");
        }, ModalPresentation.Dialog);
        var owner = await opened.Task.WaitAsync(NestedModalFixture.Timeout);
        await fixture.LayoutAsync();
        var original = fixture.Host.GetVisualDescendants().OfType<TextBox>().Single();
        original.Text = "draft";

        // Act
        var child = owner.ShowChildAsync(AppShellOverlays.NumberPicker, 42, ModalPresentation.Dialog, visibility);
        var picker = await fixture.ReadPickerAsync();
        await fixture.LayoutAsync();
        var childView = fixture.Host.Dialog!.Content.Should().BeOfType<NumberPickerView>().Which;
        picker.Accept();
        await fixture.LayoutAsync();

        // Assert
        fixture.Host.Dialog!.Content.Should().BeOfType<ParentDraft>();
        childView.IsAttachedToVisualTree().Should().BeFalse();
        (await child.WaitAsync(NestedModalFixture.Timeout)).Should().Be(new OverlayResult<string>.Completed("42"));
        fixture.Host.GetVisualDescendants().OfType<TextBox>().Should().ContainSingle()
            .Which.Should().BeSameAs(original);
        original.Text.Should().Be("draft");
        parent.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task InactiveParent_CannotOpenASecondChildAheadOfTheFirst()
    {
        // Arrange
        await using var fixture = new NestedModalFixture();
        var parent = await fixture.OpenParentAsync(ModalPresentation.Dialog);
        await fixture.LayoutAsync();
        var first = parent.Context.ShowChildAsync(AppShellOverlays.NumberPicker, 42, ModalPresentation.Dialog);
        var picker = await fixture.ReadPickerAsync();
        await fixture.LayoutAsync();

        // Act
        var second = await parent.Context.ShowChildAsync(
            AppShellOverlays.NumberPicker, 84, ModalPresentation.Dialog).WaitAsync(NestedModalFixture.Timeout);

        // Assert
        second.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.OwnerInactive));
        fixture.Probe.Opened.Reader.TryRead(out _).Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().BeOfType<NumberPickerView>().Which.DataContext.Should().BeSameAs(picker);
        first.IsCompleted.Should().BeFalse();
    }
}
