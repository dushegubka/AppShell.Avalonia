namespace AppShell.Avalonia.Tests.Overlays.Nesting;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Nesting.Support;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;

public sealed class FormPresentationTests
{
    [AvaloniaFact]
    public async Task Presentation_UsesRegisteredTypeWhenFactoryReturnsDerivedView()
    {
        // Arrange
        var probe = new OverlayProbe();
        await using var container = new ServiceCollection().AddSingleton(probe).AddScoped<PickerDependency>()
            .AddAppShell()
            .AddAppShellOverlay<NumberPickerViewModel, UserControl, int, string>((_, viewModel) => new NumberPickerView(viewModel))
            .BuildServiceProvider(validateScopes: true);
        await using var f = new GeneratedOverlayFixture(container);
        var parent = new ShellOverlayTarget<int, string>(typeof(UserControl));
        var target = AppShellOverlays.Alternative;
        f.Session.Forms.Present(parent, target, ModalPresentation.BottomSheet);
        var root = f.Session.Dialogs.ShowAsync(parent, 11);
        var viewModel = await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(NestedModalFixture.Timeout);
        await f.LayoutAsync();

        // Act
        var child = viewModel.Context.ShowChildAsync(target, 42);
        var sheet = await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(NestedModalFixture.Timeout);
        await f.LayoutAsync();

        // Assert
        f.Host.BottomSheet.Should().NotBeNull();
        sheet.Accept();
        await child.WaitAsync(NestedModalFixture.Timeout);
        viewModel.Accept();
        await root.WaitAsync(NestedModalFixture.Timeout);
    }

    [AvaloniaFact]
    public async Task Presentation_TwoChildrenOfOneForm_UseSeparateRulesAndReturnData()
    {
        // Arrange
        await using var f = new NestedModalFixture();
        var parent = AppShellOverlays.NumberPicker;
        var alternate = AppShellOverlays.Alternative;
        f.Session.Forms.Present(parent, parent, ModalPresentation.Dialog, ParentModalVisibility.KeepVisible);
        f.Session.Forms.Present(parent, alternate, ModalPresentation.BottomSheet);
        var root = f.Session.Dialogs.ShowAsync(parent, 11);
        var viewModel = await f.ReadPickerAsync();
        await f.LayoutAsync();

        // Act
        var first = viewModel.Context.ShowChildAsync(parent, 21);
        var dialog = await f.ReadPickerAsync();
        await f.LayoutAsync();
        f.Host.ParentDialog.Should().NotBeNull();
        dialog.Accept();
        var one = await first.WaitAsync(NestedModalFixture.Timeout);
        var second = viewModel.Context.ShowChildAsync(alternate, 41);
        var sheet = await f.ReadPickerAsync();
        await f.LayoutAsync();

        // Assert
        f.Host.BottomSheet!.Content.Should().BeOfType<AlternativePickerView>();
        f.Host.ParentDialog.Should().BeNull();
        sheet.Accept();
        var two = await second.WaitAsync(NestedModalFixture.Timeout);
        one.Should().Be(new OverlayResult<string>.Completed("21"));
        two.Should().Be(new OverlayResult<string>.Completed("41"));
        viewModel.Accept();
        (await root.WaitAsync(NestedModalFixture.Timeout)).Should().Be(new OverlayResult<string>.Completed("11"));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Presentation_ExplicitChoiceWinsAndDefaultsStayInTheOwningWindow(bool explicitChoice)
    {
        // Arrange
        await using var f = new NestedModalFixture();
        await using var other = new NestedModalFixture();
        var parent = AppShellOverlays.NumberPicker;
        var child = AppShellOverlays.Alternative;
        f.Session.Forms.Present(parent, child, ModalPresentation.BottomSheet);
        var selected = explicitChoice ? f : other;
        var shown = selected.Session.Dialogs.ShowAsync(parent, 11);
        var viewModel = await selected.ReadPickerAsync();
        await selected.LayoutAsync();

        // Act
        var pending = explicitChoice
            ? viewModel.Context.ShowChildAsync(child, 42, ModalPresentation.Dialog)
            : viewModel.Context.ShowChildAsync(child, 42);
        var picker = await selected.ReadPickerAsync();
        await selected.LayoutAsync();

        // Assert
        selected.Host.Dialog!.Content.Should().BeOfType<AlternativePickerView>();
        selected.Host.BottomSheet.Should().BeNull();
        picker.Accept();
        await pending.WaitAsync(NestedModalFixture.Timeout);
        viewModel.Accept();
        await shown.WaitAsync(NestedModalFixture.Timeout);
    }
}
