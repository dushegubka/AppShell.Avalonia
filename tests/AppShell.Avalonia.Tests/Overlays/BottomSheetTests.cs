namespace AppShell.Avalonia.Tests.Overlays;

using System.Reflection;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Tests.Platform;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class BottomSheetTests
{
    [AvaloniaTheory]
    [InlineData(BottomSheetScrollMode.ExpandFirst, true)]
    [InlineData(BottomSheetScrollMode.ScrollFirst, false)]
    [InlineData(BottomSheetScrollMode.HandleOnly, false)]
    public async Task ScrollMode_ControlsWhetherToExpandOrScroll(BottomSheetScrollMode mode, bool expand)
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Host.BottomSheetScrollMode = mode;
        var pending = fixture.Session.BottomSheets.ShowAsync<int, string>(1,
            static _ => new Border { Height = 1400 }, new BottomSheetDetents([0.4, 0.7, 1]));
        await fixture.LayoutAsync();
        var pane = fixture.Drawer.GetVisualDescendants().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        await fixture.LayoutAsync();
        var scroll = fixture.Drawer.GetVisualDescendants().OfType<ScrollContentPresenter>()
            .Single(item => item.Extent.Height > 1000);
        var initial = fixture.Drawer.DrawerLength;

        // Act
        var id = ScrollGestureEventArgs.GetNextFreeId();
        scroll.RaiseEvent(new ScrollGestureEventArgs(id, new Vector(0, 60)));
        scroll.RaiseEvent(new ScrollGestureEventArgs(id, new Vector(0, 30)));
        scroll.RaiseEvent(new ScrollGestureEndedEventArgs(id));
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(expand ? fixture.Drawer.Bounds.Height * 0.7 : initial, 1);
        (scroll.Offset.Y > 0).Should().Be(!expand);
        pending.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ExpandFirst_ExpandsBeforeNestedViewerScrolls()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Host.BottomSheetScrollMode = BottomSheetScrollMode.ExpandFirst;
        var nested = new ScrollViewer { Height = 100, Content = new Border { Height = 1400 } };
        var pending = fixture.Session.BottomSheets.ShowAsync<int, string>(1,
            _ => nested, new BottomSheetDetents([0.5, 0.9]));
        await fixture.LayoutAsync();
        var pane = fixture.Drawer.GetVisualDescendants().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        await fixture.LayoutAsync();

        // Act
        var start = nested.TranslatePoint(new Point(42, 80), fixture.Window)!.Value;
        using var pointer = fixture.Window.TouchBegin(start);
        fixture.Window.TouchMove(pointer, start - new Vector(0, 40));
        fixture.Window.TouchMove(pointer, start - new Vector(0, 65));
        fixture.Window.TouchEnd(pointer, start - new Vector(0, 65));
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.9, 1);
        nested.Offset.Y.Should().Be(0);
        pending.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AutoHeight_GrowsShrinksAndCapsContentAtTheViewport()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        fixture.Host.MaxBottomSheetHeight = 310;
        var body = new Border { Height = 50 };
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => body);
        await fixture.LayoutAsync();
        var original = fixture.Drawer.DrawerLength;

        // Act
        body.Height = 175;
        await fixture.LayoutAsync();

        // Assert
        original.Should().BeApproximately(82, 1);
        fixture.Drawer.DrawerLength.Should().BeApproximately(original + 125, 1);
        body.Height = 900;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(310, 1);
        fixture.Window.Height = 240;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeLessThanOrEqualTo(240);
        body.Height = 50;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(original, 1);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task DrawerClose_WaitsForTheGuardAndKeepsTheSameFormOnRefusal()
    {
        await using var fixture = new Fixture();
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = 0;
        var editor = new TextBox { Text = "draft" };
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, context =>
        {
            context.CanDismissAsync = async _ =>
            {
                if (++attempts != 1)
                {
                    return true;
                }

                started.TrySetResult();
                return await decision.Task;
            };
            return editor;
        });
        await fixture.LayoutAsync();

        fixture.Drawer.IsOpen = false;
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        fixture.Drawer.IsOpen.Should().BeTrue();
        sheet.IsCompleted.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        attempts.Should().Be(1);

        decision.SetResult(false);
        await fixture.LayoutAsync();
        fixture.Drawer.IsOpen.Should().BeTrue();
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(editor);
        editor.Text.Should().Be("draft");

        fixture.Drawer.IsOpen = false;
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        attempts.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Escape_CanConfirmAboveTheGuardedDialogBeforeTheRegularQueue()
    {
        await using var fixture = new Fixture();
        var editor = new TextBox { Text = "draft" };
        var declined = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shown = fixture.Session.Dialogs.ShowAsync<int, string>(1, context =>
        {
            context.CanDismissAsync = async request =>
            {
                var confirmed = await request.ConfirmAsync("Discard draft?");
                if (!confirmed)
                {
                    declined.TrySetResult();
                }

                return confirmed;
            };
            return editor;
        });
        var queued = fixture.Session.Dialogs.ShowAsync<int, string>(2, static _ => "queued");
        await fixture.LayoutAsync();

        fixture.Host.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
        await fixture.LayoutAsync();

        var confirmation = fixture.Host.Dialog!.Content.Should().BeOfType<ConfirmationPrompt>().Which;
        confirmation.CancelCommand.Execute(null);
        await declined.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.LayoutAsync();

        fixture.Host.Dialog!.Content.Should().BeSameAs(editor);
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(editor);
        editor.Text.Should().Be("draft");
        shown.IsCompleted.Should().BeFalse();
        queued.IsCompleted.Should().BeFalse();

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.LayoutAsync();
        ((ConfirmationPrompt)fixture.Host.Dialog!.Content).ConfirmCommand.Execute(null);
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        fixture.Host.Dialog!.Content.Should().Be("queued");
    }

    [AvaloniaFact]
    public async Task CancelChecksTheGuardButCompletingTheFormReturnsItsValue()
    {
        await using var fixture = new Fixture();
        OverlayContext<int, string>? form = null;
        var attempted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shown = fixture.Session.Dialogs.ShowAsync<int, string>(1, context =>
        {
            form = context;
            context.CanDismissAsync = _ =>
            {
                attempted.TrySetResult();
                return ValueTask.FromResult(false);
            };
            return "draft";
        });
        await fixture.LayoutAsync();

        form!.Cancel();
        await attempted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        shown.IsCompleted.Should().BeFalse();
        form.Complete("saved");

        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Completed("saved"));
    }

    [AvaloniaFact]
    public async Task AFailedGuardKeepsTheFormOpenAndAllowsAnotherAttempt()
    {
        await using var fixture = new Fixture();
        var attempts = 0;
        var shown = fixture.Session.Dialogs.ShowAsync<int, string>(1, context =>
        {
            context.CanDismissAsync = _ => ++attempts == 1
                ? throw new InvalidOperationException()
                : ValueTask.FromResult(true);
            return "draft";
        });
        await fixture.LayoutAsync();

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.LayoutAsync();

        shown.IsCompleted.Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().Be("draft");

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task ClosingTheWindow_CancelsThePendingGuardAndClosesItsForm()
    {
        await using var fixture = new Fixture();
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, context =>
        {
            context.CanDismissAsync = async request =>
            {
                using var callback = request.CancellationToken.Register(static () => throw new InvalidOperationException());
                started.TrySetResult(request.CancellationToken);
                return await request.ConfirmAsync("Discard draft?");
            };
            return new TextBox { Text = "draft" };
        });

        await fixture.LayoutAsync();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.LayoutAsync();
        fixture.Host.Dialog!.Content.Should().BeOfType<ConfirmationPrompt>();

        fixture.Window.Close();

        token.IsCancellationRequested.Should().BeTrue();
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        fixture.Host.HasModal.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ShowAsync_Apply_ReturnsValueAndRestoresOpener()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Opener.Focus().Should().BeTrue();
        var input = new Filters("notes", false);
        var selected = new Filters("draft", true);
        OverlayContext<Filters, Filters>? editorContext = null;
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<Filters>(static model => model is not null,
            static (model, _) => new TextBox { Text = model!.Query }));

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
        await using var fixture = new Fixture();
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
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<Filters>.Closed(OverlayDismissal.Dismissed));
        fixture.Drawer.IsOpen.Should().BeFalse();
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task NativeDrawerCloses_DismissesCurrentSheetAndOpensNextQueuedSheet()
    {
        // Arrange
        await using var fixture = new Fixture();
        OverlayContext<string, string>? firstContext = null;
        var first = fixture.Session.BottomSheets.ShowAsync<string, string>("first", context =>
        {
            firstContext = context;
            return new TextBox { Text = context.Input };
        });
        var second = fixture.Session.BottomSheets.ShowAsync<string, string>("second", static context => new TextBox { Text = context.Input });
        await fixture.LayoutAsync();

        // Act
        fixture.Drawer.IsOpen = false;
        firstContext!.Complete("late");

        // Assert
        (await first.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        await fixture.LayoutAsync();
        fixture.Drawer.IsOpen.Should().BeTrue();
        second.IsCompleted.Should().BeFalse();
        fixture.Drawer.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(box => box.IsEffectivelyVisible && box.Text == "second");
        await fixture.Session.Navigation.GoBackAsync();
        (await second.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task ShowAsync_QueuesWithDialogsInPresentationOrder()
    {
        // Arrange
        await using var fixture = new Fixture();
        var dialog = fixture.Session.Dialogs.ShowAsync<int, string>(1, static _ => "dialog");

        // Act
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(2, static _ => "sheet");
        await fixture.LayoutAsync();

        // Assert
        fixture.Host.Dialog!.Content.Should().Be("dialog");
        fixture.Drawer.IsOpen.Should().BeFalse();
        await fixture.Session.Navigation.GoBackAsync();
        (await dialog.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        await fixture.LayoutAsync();
        fixture.Drawer.IsOpen.Should().BeTrue();
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CloseWindow_ClosesOnlyItsOwnBottomSheet()
    {
        // Arrange
        await using var firstWindow = new Fixture();
        await using var secondWindow = new Fixture();
        var first = firstWindow.Session.BottomSheets.ShowAsync<string, string>("first", static context => context.Input);
        var second = secondWindow.Session.BottomSheets.ShowAsync<string, string>("second", static context => context.Input);
        await secondWindow.LayoutAsync();

        // Act
        firstWindow.Window.Close();

        // Assert
        (await first.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        second.IsCompleted.Should().BeFalse();
        secondWindow.Drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task BackdropClick_ClosesNativeDrawerWithoutApplying()
    {
        // Arrange
        await using var fixture = new Fixture();
        var sheet = fixture.Session.BottomSheets.ShowAsync<string, string>("filter",
            static context => new TextBox { Text = context.Input });
        await fixture.LayoutAsync();

        // Act
        var positionAboveDrawer = new Point(240, 32);
        fixture.Window.MouseDown(positionAboveDrawer, MouseButton.Left);
        fixture.Window.MouseUp(positionAboveDrawer, MouseButton.Left);

        // Assert
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        fixture.Drawer.IsOpen.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RemovingHostTemplate_ClosesActiveSheetAndRejectsFutureRequests()
    {
        // Arrange
        await using var fixture = new Fixture();
        var sheet = fixture.Session.BottomSheets.ShowAsync<string, string>("filter", static context => context.Input);
        await fixture.LayoutAsync();

        // Act
        fixture.Host.Template = null;
        fixture.Host.ApplyTemplate();

        // Assert
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        await FluentActions.Awaiting(() => fixture.Session.BottomSheets.ShowAsync<string, string>("new", static context => context.Input))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [AvaloniaFact]
    public async Task Detents_SetTheInitialHeightAndResizeTheSameSheet()
    {
        await using var fixture = new Fixture();
        var editor = new TextBox { Text = "draft" };
        var detents = new BottomSheetDetents([0.35, 0.75], 0);
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor, detents);
        await fixture.LayoutAsync();

        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.35, 1);
        (await fixture.Session.BottomSheets.SetDetentAsync(1)).Should().BeTrue();
        await fixture.LayoutAsync();

        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.75, 1);
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(editor);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Detents_SnapAfterDraggingTheNativeThumb()
    {
        await using var fixture = new Fixture();
        var detents = new BottomSheetDetents([0.35, 0.75]);
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter", detents);
        await fixture.LayoutAsync();
        var thumb = fixture.Drawer.GetVisualDescendants().OfType<Thumb>()
            .Should().ContainSingle(handle => AppShellOverlayHost.GetIsBottomSheetResizeHandle(handle)).Which;

        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent, Vector = new Vector(2, 10) });
        thumb.RaiseEvent(new VectorEventArgs
        {
            RoutedEvent = Thumb.DragCompletedEvent,
            Vector = new Vector(2, 10 - fixture.Drawer.Bounds.Height * 0.4)
        });
        await fixture.LayoutAsync();

        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.75, 1);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Detents_FollowTheViewportAboveTheKeyboard()
    {
        var inputPane = new TestInputPane();
        await using var fixture = new Fixture(inputPane.Feature);
        var editor = new TextBox { Text = "draft" };
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor,
            new BottomSheetDetents([0.35, 0.75], 1));
        await fixture.LayoutAsync();
        var originalHeight = fixture.Drawer.DrawerLength;
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(editor);

        var keyboardTop = fixture.Window.ClientSize.Height - 150;
        inputPane.SetOcclusion(new Rect(0, keyboardTop, fixture.Window.ClientSize.Width, 150));
        await fixture.LayoutAsync();

        fixture.Drawer.DrawerLength.Should().BeLessThan(originalHeight);
        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.75, 1);
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(editor);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Handle_IsHiddenByDefaultAndRespondsToHostToggle()
    {
        // Arrange
        await using var fixture = new Fixture();
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await fixture.LayoutAsync();
        var handle = fixture.Drawer.GetVisualDescendants().OfType<Border>()
            .Should().ContainSingle(control => control.Name == "BottomSheetHandle").Which;

        // Assert
        handle.IsEffectivelyVisible.Should().BeFalse();

        // Act
        fixture.Host.ShowBottomSheetHandle = true;
        await fixture.LayoutAsync();

        // Assert
        handle.IsEffectivelyVisible.Should().BeTrue();
        handle.IsHitTestVisible.Should().BeFalse();
        handle.Bounds.Width.Should().Be(36);
        handle.Bounds.Height.Should().Be(4);

        // Act
        fixture.Host.ShowBottomSheetHandle = false;
        await fixture.LayoutAsync();

        // Assert
        handle.IsEffectivelyVisible.Should().BeFalse();
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Handle_UsesTheControlThemeSuppliedByItsHost()
    {
        // Arrange
        await using var fixture = new Fixture();
        var brush = Brushes.Coral;
        fixture.Host.ShowBottomSheetHandle = true;
        fixture.Host.BottomSheetHandleTheme = new ControlTheme(typeof(Border))
        {
            Setters =
            {
                new Setter(InputElement.FocusableProperty, true),
                new Setter(Layoutable.WidthProperty, 52d),
                new Setter(Layoutable.HeightProperty, 6d),
                new Setter(Layoutable.HorizontalAlignmentProperty, HorizontalAlignment.Center),
                new Setter(Border.CornerRadiusProperty, new CornerRadius(3)),
                new Setter(Border.BackgroundProperty, brush)
            }
        };

        // Act
        var editor = new TextBox();
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor);
        await fixture.LayoutAsync();
        var handle = fixture.Drawer.GetVisualDescendants().OfType<Border>()
            .Should().ContainSingle(control => control.Name == "BottomSheetHandle").Which;

        // Assert
        handle.IsEffectivelyVisible.Should().BeTrue();
        handle.Focusable.Should().BeFalse();
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(editor);
        handle.Bounds.Width.Should().Be(52);
        handle.Bounds.Height.Should().Be(6);
        handle.CornerRadius.Should().Be(new CornerRadius(3));
        handle.Background.Should().BeSameAs(brush);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Handle_DefaultBrushFollowsThemeVariant()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Window.RequestedThemeVariant = ThemeVariant.Light;
        fixture.Host.ShowBottomSheetHandle = true;
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await fixture.LayoutAsync();
        var handle = fixture.Drawer.GetVisualDescendants().OfType<Border>()
            .Should().ContainSingle(control => control.Name == "BottomSheetHandle").Which;
        var light = handle.Background.Should().BeAssignableTo<ISolidColorBrush>().Which.Color;

        // Act
        fixture.Window.RequestedThemeVariant = ThemeVariant.Dark;
        await fixture.LayoutAsync();

        // Assert
        handle.Background.Should().BeAssignableTo<ISolidColorBrush>().Which.Color.Should().NotBe(light);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(120)]
    [InlineData(220)]
    public async Task InputPane_LeavesBottomSheetAboveKeyboardAndRestoresItsPosition(double keyboardHeight)
    {
        // Arrange
        var inputPane = new TestInputPane();
        await using var fixture = new Fixture(inputPane.Feature);
        var editor = new TextBox { Text = "Draft" };
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor);
        await fixture.LayoutAsync();
        var nativePane = fixture.Drawer.GetVisualDescendants().OfType<Panel>()
            .Should().ContainSingle(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView).Which;
        // The viewport assertions concern the final layout, independent of the native opening animation's clock.
        nativePane.Transitions = null;
        await fixture.LayoutAsync();
        var originalBottom = DrawerBottom();
        var keyboardTop = fixture.Window.ClientSize.Height - keyboardHeight;
        var originalHostBounds = fixture.Host.Bounds;

        // Act
        inputPane.SetOcclusion(new Rect(0, keyboardTop, fixture.Window.ClientSize.Width, keyboardHeight));
        await fixture.LayoutAsync();

        // Assert
        DrawerBottom().Should().BeApproximately(keyboardTop, 1);
        nativePane.MaxHeight.Should().BeApproximately(fixture.Drawer.Bounds.Height, 1);
        fixture.Host.Bounds.Should().Be(originalHostBounds);
        var editorTop = editor.TranslatePoint(default, fixture.Window)!.Value.Y;
        editorTop.Should().BeGreaterThanOrEqualTo(0);
        (editorTop + editor.Bounds.Height).Should().BeLessThanOrEqualTo(keyboardTop);
        sheet.IsCompleted.Should().BeFalse();

        // Act
        inputPane.SetOcclusion(default);
        await fixture.LayoutAsync();

        // Assert
        DrawerBottom().Should().BeApproximately(originalBottom, 1);
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(editor);
        editor.Text.Should().Be("Draft");
        sheet.IsCompleted.Should().BeFalse();

        double DrawerBottom() => fixture.Drawer.TranslatePoint(new Point(0, fixture.Drawer.Bounds.Height), fixture.Window)!.Value.Y;
    }

    private sealed class TestInputPane
    {
        private Rect _occlusion;
        private EventHandler<InputPaneStateEventArgs>? _changed;

        public TestInputPane()
        {
            Feature = PlatformFeatureProxy.Wrap<IInputPane>(Invoke);
        }

        public IInputPane Feature { get; }

        private InputPaneState State => _occlusion.Height > 0 ? InputPaneState.Open : InputPaneState.Closed;

        public void SetOcclusion(Rect bounds)
        {
            var previous = _occlusion;
            _occlusion = bounds;
            _changed?.Invoke(this, new InputPaneStateEventArgs(State, previous, bounds));
        }

        private object? Invoke(MethodInfo method, object?[]? args)
        {
            switch (method.Name)
            {
                case "get_" + nameof(IInputPane.State):
                    return State;
                case "get_" + nameof(IInputPane.OccludedRect):
                    return _occlusion;
                case "add_" + nameof(IInputPane.StateChanged):
                    _changed += (EventHandler<InputPaneStateEventArgs>)args![0]!;
                    return null;
                case "remove_" + nameof(IInputPane.StateChanged):
                    _changed -= (EventHandler<InputPaneStateEventArgs>)args![0]!;
                    return null;
                default:
                    return null;
            }
        }
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_OnResize_MovesTheSameFormAndKeepsItsResult()
    {
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor.Value);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var input = new Filters("initial", false);
        OverlayContext<Filters, Filters>? context = null;
        var creations = 0;
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<Filters>(static model => model is not null,
            static (model, _) => new TextBox { Text = model!.Query }));
        var result = fixture.Session.Modals.ShowAsync<Filters, Filters>(input, request =>
        {
            creations++;
            context = request;
            return request.Input;
        }, new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        await fixture.LayoutAsync();

        fixture.Host.HasModal.Should().BeTrue();
        fixture.Host.IsContentBlocked.Should().BeFalse();
        var form = FindPopupForm(fixture);
        form.Text = "draft";

        fixture.Window.Width = 480;
        await fixture.LayoutAsync();

        fixture.Host.BottomSheet!.Content.Should().BeSameAs(input);
        fixture.Host.IsContentBlocked.Should().BeTrue();
        fixture.Drawer.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(control => control.IsEffectivelyVisible).Which.Should().BeSameAs(form);
        form.Text.Should().Be("draft");
        result.IsCompleted.Should().BeFalse();

        fixture.Window.Width = 800;
        await fixture.LayoutAsync();

        fixture.Host.BottomSheet.Should().BeNull();
        FindPopupForm(fixture).Should().BeSameAs(form);
        form.Text.Should().Be("draft");
        creations.Should().Be(1);

        var selected = new Filters("warehouse 42", true);
        context!.Complete(selected);
        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<Filters>.Completed(selected));
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenAnchorDisappears_CanKeepTheSameFormInASheet()
    {
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor.Value);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var form = new TextBox { Text = "draft" };
        var result = fixture.Session.Modals.ShowAsync<int, string>(1, _ => form,
            new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet, FallbackOnAnchorLoss: true));
        await fixture.LayoutAsync();
        FindPopupForm(fixture).Should().BeSameAs(form);

        fixture.Opener.IsVisible = false;
        await fixture.LayoutAsync();
        fixture.Opener.IsVisible = true;
        await fixture.LayoutAsync();

        fixture.Host.BottomSheet!.Content.Should().BeSameAs(form);
        form.Text.Should().Be("draft");
        result.IsCompleted.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenAnchorDisappearsWithoutFallback_ClosesWithAnchorUnavailable()
    {
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor.Value);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var result = fixture.Session.Modals.ShowAsync<int, string>(1, static _ => "picker",
            new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        await fixture.LayoutAsync();

        fixture.Opener.IsVisible = false;

        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.AnchorUnavailable));
        fixture.Host.HasModal.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_CanAskForConfirmationWithoutReplacingTheFormOrSkippingTheQueue()
    {
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor.Value);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var form = new TextBox { Text = "draft" };
        OverlayContext<int, string>? context = null;
        var shown = fixture.Session.Modals.ShowAsync<int, string>(1, request =>
        {
            context = request;
            request.CanDismissAsync = async pending => await pending.ConfirmAsync("Discard draft?");
            return form;
        }, new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        var queued = fixture.Session.Dialogs.ShowAsync<int, string>(2, static _ => "queued");
        await fixture.LayoutAsync();

        FindPopupForm(fixture).Should().BeSameAs(form);
        fixture.Host.Dialog.Should().BeNull();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.LayoutAsync();
        var confirmation = fixture.Host.Dialog!.Content.Should().BeOfType<ConfirmationPrompt>().Which;
        confirmation.CancelCommand.Execute(null);
        await fixture.LayoutAsync();

        FindPopupForm(fixture).Should().BeSameAs(form);
        form.Text.Should().Be("draft");
        shown.IsCompleted.Should().BeFalse();
        queued.IsCompleted.Should().BeFalse();

        context!.Complete("accepted");
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Completed("accepted"));
        fixture.Host.Dialog!.Content.Should().Be("queued");
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_CustomTemplateReceivesTheSamePresentationAndKeepsTheForm()
    {
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor.Value);
        Decorator? templateRoot = null;
        OverlayPresentation? templateData = null;
        fixture.Host.PopupTemplate = new FuncDataTemplate<OverlayPresentation>((presentation, _) =>
        {
            templateData = presentation;
            templateRoot = new Decorator();
            AppShellOverlayHost.SetPresentationContent(templateRoot, presentation);
            return templateRoot;
        });
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var form = new TextBox();
        var shown = fixture.Session.Modals.ShowAsync<int, string>(1, _ => form,
            new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        await fixture.LayoutAsync();

        templateRoot!.DataContext.Should().BeSameAs(templateData);
        FindPopupForm(fixture).Should().BeSameAs(form);

        fixture.Window.Width = 480;
        await fixture.LayoutAsync();

        fixture.Host.BottomSheet.Should().BeSameAs(templateData);
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(form);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenOpeningFails_FaultsTheRequestAndAdvancesTheModalQueue()
    {
        const string TemplateFailure = "The popup template could not be built.";
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor.Value);
        fixture.Host.PopupTemplate = new FuncDataTemplate<OverlayPresentation>(
            static (_, _) => throw new InvalidOperationException(TemplateFailure));
        await fixture.LayoutAsync();
        var shown = fixture.Session.Modals.ShowAsync<int, string>(1, static _ => "picker",
            new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        var queued = fixture.Session.Dialogs.ShowAsync<int, string>(2, static _ => "queued");
        await fixture.LayoutAsync();
        fixture.Host.BottomSheet.Should().NotBeNull();

        fixture.Window.Width = 800;
        await fixture.LayoutAsync();

        Func<Task> waitForFault = async () => await shown.WaitAsync(TimeSpan.FromSeconds(5));
        await waitForFault.Should().ThrowAsync<InvalidOperationException>().WithMessage(TemplateFailure);
        fixture.Host.Dialog!.Content.Should().Be("queued");
        queued.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenFormCompletesOnAttach_ClosesAndCanReuseTheAnchor()
    {
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor.Value);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var mode = new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet);
        var shown = fixture.Session.Modals.ShowAsync<int, string>(1, request =>
        {
            var form = new TextBox();
            form.AttachedToVisualTree += (_, _) => request.Complete("accepted");
            return form;
        }, mode);

        await fixture.LayoutAsync();

        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Completed("accepted"));
        fixture.Host.HasModal.Should().BeFalse();
        var second = new TextBox();
        var next = fixture.Session.Modals.ShowAsync<int, string>(2, _ => second, mode);
        await fixture.LayoutAsync();
        FindPopupForm(fixture).Should().BeSameAs(second);
        next.IsCompleted.Should().BeFalse();
    }

    private static TextBox FindPopupForm(Fixture fixture) =>
        fixture.Window.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(control => control.IsEffectivelyVisible &&
                control.GetVisualAncestors().Any(ancestor => ancestor is FlyoutPresenter)).Which;

    [AvaloniaFact]
    public async Task AdaptiveDialog_OnResize_MovesSameEditorAndKeepsItsResult()
    {
        // Arrange
        await using var fixture = new Fixture();
        var input = new Filters("initial", false);
        var wanted = new Filters("final", true);
        OverlayContext<Filters, Filters>? context = null;
        var creations = 0;
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<Filters>(static model => model is not null,
            static (model, _) => new TextBox { Text = model!.Query }));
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
        await using var fixture = new Fixture();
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

    private sealed record Filters(string Query, bool ActiveOnly);

    private sealed class Fixture : IAsyncDisposable
    {
        public Fixture(IInputPane? inputPane = null)
        {
            Host = new AppShellOverlayHost { Session = Session, Content = Opener };
            Window = inputPane is null ? new Window() : new Window(PlatformFeatureProxy.CreateWindow(inputPane));
            Window.Width = 480;
            Window.Height = 400;
            Window.Content = Host;
            Window.Styles.Add(new FluentTheme());
            var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
            Window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
            Host.Theme = Window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
            Window.Show();
        }

        public AppShellOverlayHost Host { get; }
        public AppShellSession Session { get; } = new();
        public Button Opener { get; } = new() { Content = "Filters" };
        public Window Window { get; }
        public DrawerPage Drawer => Host.GetVisualDescendants().OfType<DrawerPage>().Should().ContainSingle().Which;

        public async Task LayoutAsync() =>
            await Dispatcher.UIThread.InvokeAsync(Window.UpdateLayout, DispatcherPriority.Background);

        public async ValueTask DisposeAsync()
        {
            if (Window.IsVisible)
            {
                Window.Close();
            }

            await Session.DisposeAsync();
        }
    }
}
