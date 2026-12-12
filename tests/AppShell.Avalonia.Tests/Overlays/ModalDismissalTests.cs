namespace AppShell.Avalonia.Tests.Overlays;

using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class ModalDismissalTests
{
    [AvaloniaFact]
    public async Task Dialog_ShellDefaultsAndViewOverride_FilterBeforeConsultingTheGuard()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Shell.Dialogs = new ModalOptions { DismissOn = ModalDismissal.Shortcut };
        fixture.Shell.Dialogs.DismissGestures.Add(KeyGesture.Parse("Ctrl+W"));
        var shown = fixture.Show(ModalPresentation.Dialog);
        await fixture.LayoutAsync();

        // Act
        fixture.Key(Key.Escape);
        await fixture.Session.Navigation.GoBackAsync();
        fixture.Host.Dialog!.DismissCommand.Execute(null);
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Should().BeEmpty();
        fixture.Host.Dialog!.ShowCloseButton.Should().BeFalse();
        fixture.Key(Key.W, KeyModifiers.Control);
        await fixture.LayoutAsync();
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Shortcut);

        Modal.SetDismissOn(fixture.Editor, ModalDismissal.Escape | ModalDismissal.CloseButton);
        fixture.Host.Dialog!.ShowCloseButton.Should().BeTrue();
        fixture.Key(Key.W, KeyModifiers.Control);
        fixture.Key(Key.Escape);
        await fixture.LayoutAsync();
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Shortcut, ModalDismissTrigger.Escape);
        fixture.Allow = true;
        fixture.Host.Dialog!.DismissCommand.Execute(null);
        await fixture.ExpectClosedAsync(shown);
        fixture.Triggers.Last().Should().Be(ModalDismissTrigger.CloseButton);
    }

    [AvaloniaFact]
    public async Task None_ExplicitCancelAndCommandRemainGuarded()
    {
        // Arrange
        await using var fixture = new Fixture();
        Modal.SetDismissOn(fixture.Editor, ModalDismissal.None);
        var shown = fixture.Show(ModalPresentation.Dialog);
        await fixture.LayoutAsync();

        // Act
        fixture.Window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
        fixture.Key(Key.Escape);
        fixture.Context!.Cancel();
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Programmatic);
        shown.IsCompleted.Should().BeFalse();
        fixture.Allow = true;
        Modal.GetDismissCommand(fixture.Editor)!.Execute(null);
        await fixture.ExpectClosedAsync(shown);
        fixture.Triggers.Last().Should().Be(ModalDismissTrigger.Command);
    }

    [AvaloniaFact]
    public async Task AdaptiveModal_UsesDefaultsForTheCurrentSurface()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Shell.Dialogs = new ModalOptions { DismissOn = ModalDismissal.Backdrop };
        fixture.Shell.BottomSheets = new ModalOptions { DismissOn = ModalDismissal.Back };
        var shown = fixture.Show(new ModalPresentation.Adaptive(650, ModalPlacement.BottomSheet,
            ModalPlacement.Dialog));
        await fixture.LayoutAsync();

        // Act
        fixture.Touch(new Point(18, 30));
        await fixture.LayoutAsync();
        fixture.Window.Width = 480;
        await fixture.LayoutAsync();
        fixture.Key(Key.Escape);
        fixture.Allow = true;
        await fixture.Session.Navigation.GoBackAsync();

        // Assert
        await fixture.ExpectClosedAsync(shown);
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Backdrop, ModalDismissTrigger.Back);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task CustomSheet_BackdropAndSwipeWorkIndependently(bool swipe, bool backdrop)
    {
        // Arrange
        await using var fixture = new Fixture();
        var drawer = fixture.Host.GetVisualDescendants().OfType<DrawerPage>().Single();
        drawer.Template = new FuncControlTemplate<DrawerPage>((owner, _) =>
        {
            var background = new Border { Background = Brushes.Gray };
            Modal.SetIsBackdrop(background, true);
            var surface = new Border
            {
                Background = Brushes.White, VerticalAlignment = VerticalAlignment.Bottom,
                Height = 240, Padding = new Thickness(24), Child = fixture.Editor
            };
            Modal.SetIsSurface(surface, true);
            return new Grid { Children = { background, surface } };
        });
        var flags = (swipe ? ModalDismissal.Swipe : ModalDismissal.None) |
                    (backdrop ? ModalDismissal.Backdrop : ModalDismissal.None);
        Modal.SetDismissOn(fixture.Editor, flags);
        var shown = fixture.Show(ModalPresentation.BottomSheet);
        await fixture.LayoutAsync();

        // Act
        fixture.Touch(new Point(10, 340));
        await fixture.LayoutAsync();
        fixture.Touch(new Point(20, 20));
        await fixture.LayoutAsync();
        fixture.Touch(new Point(10, 320), swipe: true);
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Count.Should().Be((swipe ? 1 : 0) + (backdrop ? 1 : 0));
        fixture.Triggers.Contains(ModalDismissTrigger.Swipe).Should().Be(swipe);
        fixture.Triggers.Contains(ModalDismissTrigger.Backdrop).Should().Be(backdrop);
        shown.IsCompleted.Should().BeFalse();
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task FluentSheet_OnlyPermittedTouchDismisses(bool swipe, bool backdrop)
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Shell.BottomSheets.DismissOn = swipe ? ModalDismissal.Swipe : ModalDismissal.Backdrop;
        var shown = fixture.Show(ModalPresentation.BottomSheet);
        await fixture.LayoutAsync();
        var drawer = fixture.Host.GetVisualDescendants().OfType<DrawerPage>().Single();
        var pane = drawer.GetVisualDescendants().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        await fixture.LayoutAsync();

        // Act
        fixture.Touch(new Point(20, 20));
        await fixture.LayoutAsync();
        fixture.Touch(new Point(8, 320), swipe: true);
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Should().Equal(backdrop ? ModalDismissTrigger.Backdrop : ModalDismissTrigger.Swipe);
        drawer.IsOpen.Should().BeTrue();
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Popup_UsesOwnDefaultsAndAwaitsGuard()
    {
        // Arrange
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("test");
        AppShellOverlayHost.SetPopupAnchor(fixture.Shell, anchor.Value);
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

    [AvaloniaFact]
    public async Task ModifiedEscape_RequiresAnExplicitShortcut()
    {
        // Arrange
        await using var fixture = new Fixture();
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
        await using var fixture = new Fixture();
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

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PopupTemplate_FormCanOverrideTheDefaultAndExposeACommand(bool customTemplate)
    {
        // Arrange
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("test");
        AppShellOverlayHost.SetPopupAnchor(fixture.Shell, anchor.Value);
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
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<EditorModel>((_, _) =>
        {
            Modal.SetDismissOn(editor, ModalDismissal.None);
            return editor;
        }));
        var shown = fixture.Session.Popups.ShowAsync<int, string>(anchor, 1, static _ => new EditorModel());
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
    public async Task Dialog_EscapeHandledByEditor_DoesNotDismissTheForm()
    {
        // Arrange
        await using var fixture = new Fixture();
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

    private sealed class EditorModel;

    [AvaloniaFact]
    public async Task CachedDismissCommand_DoesNotCloseTheNextDialog()
    {
        // Arrange
        await using var fixture = new Fixture();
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

    [AvaloniaFact]
    public async Task Popup_ConfirmationNotifiesHostAndRestoresTheEditorOnRefusal()
    {
        // Arrange
        await using var fixture = new Fixture();
        var anchor = new PopupAnchorId("test");
        AppShellOverlayHost.SetPopupAnchor(fixture.Shell, anchor.Value);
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
            context.CanDismissAsync = async request => await request.ConfirmAsync("Discard?");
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

    private sealed class Fixture : IAsyncDisposable
    {
        public AppShellSession Session { get; } = new();
        public AppShell Shell { get; } = new();
        public AppShellOverlayHost Host { get; } = new();
        public Window Window { get; } = new() { Width = 760, Height = 520 };
        public TextBox Editor { get; } = new() { Text = "draft" };
        public List<ModalDismissTrigger> Triggers { get; } = [];
        public OverlayContext<int, string>? Context { get; private set; }
        public bool Allow { get; set; }

        public Fixture()
        {
            Shell.Session = Session;
            Shell.Items.Add(new ShellSection { Content = new ContentPage() });
            Host.Session = Session;
            Host.Content = Shell;
            Window.Content = Host;
            Window.Styles.Add(new FluentTheme());
            var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
            Window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
            Host.Theme = Window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
            Window.Show();
            Window.UpdateLayout();
        }

        public Task<OverlayResult<string>> Show(ModalPresentation mode) =>
            Session.Modals.ShowAsync<int, string>(1, CreateEditor, mode);

        public object CreateEditor(OverlayContext<int, string> context)
        {
            Context = context;
            context.CanDismissAsync = request =>
            {
                Triggers.Add(request.Trigger);
                return ValueTask.FromResult(Allow);
            };
            return Editor;
        }

        public void Key(Key key, KeyModifiers modifiers = KeyModifiers.None) =>
            Editor.RaiseEvent(new KeyEventArgs
                { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers });

        public void Touch(Point point, bool swipe = false)
        {
            using var touch = Window.TouchBegin(point);
            if (swipe)
            {
                Window.TouchMove(touch, point + new Vector(0, 40));
                point += new Vector(0, 85);
                Window.TouchMove(touch, point);
            }

            Window.TouchEnd(touch, point);
        }

        public async Task LayoutAsync() =>
            await Dispatcher.UIThread.InvokeAsync(Window.UpdateLayout, DispatcherPriority.Background);

        public async Task ExpectClosedAsync(Task<OverlayResult<string>> shown)
        {
            await LayoutAsync();
            (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should()
                .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        }

        public async ValueTask DisposeAsync()
        {
            Window.Close();
            await Session.DisposeAsync();
        }
    }
}
