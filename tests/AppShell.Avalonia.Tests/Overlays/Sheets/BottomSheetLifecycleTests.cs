namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class BottomSheetLifecycleTests
{
    [AvaloniaFact]
    public async Task ShowAsync_Apply_ReturnsValueAndRestoresOpener()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Opener.Focus().Should().BeTrue();
        var input = new Filters("notes", false);
        var selected = new Filters("draft", true);
        OverlayContext<Filters, Filters>? editorContext = null;
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<Filters>(static viewModel => viewModel is not null,
            static (viewModel, _) => new TextBox { Text = viewModel!.Query }));

        // Act
        var sheet = fixture.Session.BottomSheets.ShowAsync<Filters, Filters>(input, context =>
        {
            editorContext = context;
            return context.Input;
        });
        await fixture.LayoutAsync();

        // Assert
        var drawer = fixture.Drawer;
        drawer.IsOpen.Should().BeTrue();
        drawer.DrawerPlacement.Should().Be(DrawerPlacement.Bottom);
        drawer.DrawerLayoutBehavior.Should().Be(DrawerLayoutBehavior.Overlay);
        editorContext!.Input.Should().Be(input);
        var editor = drawer.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(control => control.IsEffectivelyVisible).Which;
        editor.DataContext.Should().BeSameAs(input);
        fixture.Opener.IsEffectivelyEnabled.Should().BeFalse();
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(editor);

        // Act
        editorContext.Complete(selected);

        // Assert
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<Filters>.Completed(selected));
        drawer.IsOpen.Should().BeFalse();
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(fixture.Opener);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShowAsync_Back_ClosesWithoutApplying(bool systemBack)
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        OverlayContext<Filters, Filters>? editorContext = null;
        var input = new Filters("saved", false);
        var sheet = fixture.Session.BottomSheets.ShowAsync<Filters, Filters>(input, context =>
        {
            editorContext = context;
            return new TextBox { Text = "unsaved" };
        });
        await fixture.LayoutAsync();
        fixture.Session.Navigation.CanGoBack.Should().BeTrue();

        // Act
        if (systemBack)
        {
            var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            fixture.Window.RaiseEvent(back);
            back.Handled.Should().BeTrue();
        }
        else
        {
            (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        }

        // Assert
        editorContext!.Complete(new Filters("late", true));
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<Filters>.Closed(OverlayDismissal.Dismissed));
        fixture.Drawer.IsOpen.Should().BeFalse();
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task NativeDrawerCloses_DismissesCurrentSheetAndOpensNextQueuedSheet()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        OverlayContext<string, string>? firstContext = null;
        var first = fixture.Session.BottomSheets.ShowAsync<string, string>("first", context =>
        {
            firstContext = context;
            return new TextBox { Text = context.Input };
        });
        var second =
            fixture.Session.BottomSheets.ShowAsync<string, string>("second",
                static context => new TextBox { Text = context.Input });
        await fixture.LayoutAsync();

        // Act
        fixture.Drawer.IsOpen = false;
        firstContext!.Complete("late");

        // Assert
        (await first.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        await fixture.LayoutAsync();
        fixture.Drawer.IsOpen.Should().BeTrue();
        second.IsCompleted.Should().BeFalse();
        fixture.Drawer.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(box => box.IsEffectivelyVisible && box.Text == "second");
        await fixture.Session.Navigation.GoBackAsync();
        (await second.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task ShowAsync_QueuesWithDialogsInPresentationOrder()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var dialog = fixture.Session.Dialogs.ShowAsync<int, string>(1, static _ => "dialog");

        // Act
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(2, static _ => "sheet");
        await fixture.LayoutAsync();

        // Assert
        fixture.Host.Dialog!.Content.Should().Be("dialog");
        fixture.Drawer.IsOpen.Should().BeFalse();
        await fixture.Session.Navigation.GoBackAsync();
        (await dialog.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        await fixture.LayoutAsync();
        fixture.Drawer.IsOpen.Should().BeTrue();
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CloseWindow_ClosesOnlyItsOwnBottomSheet()
    {
        // Arrange
        await using var firstWindow = new BottomSheetFixture();
        await using var secondWindow = new BottomSheetFixture();
        var first = firstWindow.Session.BottomSheets.ShowAsync<string, string>("first",
            static context => context.Input);
        var second =
            secondWindow.Session.BottomSheets.ShowAsync<string, string>("second", static context => context.Input);
        await secondWindow.LayoutAsync();

        // Act
        firstWindow.Window.Close();

        // Assert
        (await first.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        second.IsCompleted.Should().BeFalse();
        secondWindow.Drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task BackdropClick_ClosesNativeDrawerWithoutApplying()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var sheet = fixture.Session.BottomSheets.ShowAsync<string, string>("filter",
            static context => new TextBox { Text = context.Input });
        await fixture.LayoutAsync();

        // Act
        var positionAboveDrawer = new Point(240, 32);
        fixture.Window.MouseDown(positionAboveDrawer, MouseButton.Left);
        fixture.Window.MouseUp(positionAboveDrawer, MouseButton.Left);

        // Assert
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        fixture.Drawer.IsOpen.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RemovingHostTemplate_ClosesActiveSheetAndRejectsFutureRequests()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var sheet = fixture.Session.BottomSheets.ShowAsync<string, string>("filter", static context => context.Input);
        await fixture.LayoutAsync();

        // Act
        fixture.Host.Template = null;
        fixture.Host.ApplyTemplate();

        // Assert
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        await FluentActions.Awaiting(() =>
                fixture.Session.BottomSheets.ShowAsync<string, string>("new", static context => context.Input))
            .Should().ThrowAsync<InvalidOperationException>();
    }
}
