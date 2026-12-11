namespace AppShell.Avalonia.Tests.Overlays;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;

public sealed class NestedModalTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(ParentModalVisibility.Hide)]
    [InlineData(ParentModalVisibility.KeepVisible)]
    public async Task ChildDialog_ReturnsTypedResultAndRestoresParentBeforeTheQueue(ParentModalVisibility visibility)
    {
        // Arrange
        await using var fixture = new Fixture();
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
        (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("42"));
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
        await using var fixture = new Fixture();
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
        (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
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
        await using var fixture = new Fixture();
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
        (await parent.Pending.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("saved"));
        (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.OwnerClosed));
        (await grandchild.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.OwnerClosed));
        picker.Dependency.IsDisposed.Should().BeTrue();
        secondPicker.Dependency.IsDisposed.Should().BeTrue();
        fixture.Host.Dialog!.Content.Should().Be("queued");
        queued.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ChildModal_RejectsUnsupportedVisibilityBeforeResolvingItsViewModel()
    {
        // Arrange
        await using var fixture = new Fixture();
        var parent = await fixture.OpenParentAsync(ModalPresentation.Dialog);
        await fixture.LayoutAsync();

        // Act
        var result = await parent.Context.ShowChildAsync(AppShellOverlays.NumberPicker, 42,
            ModalPresentation.BottomSheet, ParentModalVisibility.KeepVisible).WaitAsync(_timeout);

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
        await using var fixture = new Fixture();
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
        var owner = await opened.Task.WaitAsync(_timeout);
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
        (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("42"));
        fixture.Host.GetVisualDescendants().OfType<TextBox>().Should().ContainSingle()
            .Which.Should().BeSameAs(original);
        original.Text.Should().Be("draft");
        parent.IsCompleted.Should().BeFalse();
    }

    private sealed record ParentDraft(string Text);

    [AvaloniaFact]
    public async Task InactiveParent_CannotOpenASecondChildAheadOfTheFirst()
    {
        // Arrange
        await using var fixture = new Fixture();
        var parent = await fixture.OpenParentAsync(ModalPresentation.Dialog);
        await fixture.LayoutAsync();
        var first = parent.Context.ShowChildAsync(AppShellOverlays.NumberPicker, 42, ModalPresentation.Dialog);
        var picker = await fixture.ReadPickerAsync();
        await fixture.LayoutAsync();

        // Act
        var second = await parent.Context.ShowChildAsync(
            AppShellOverlays.NumberPicker, 84, ModalPresentation.Dialog).WaitAsync(_timeout);

        // Assert
        second.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.OwnerInactive));
        fixture.Probe.Opened.Reader.TryRead(out _).Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().BeOfType<NumberPickerView>().Which.DataContext.Should().BeSameAs(picker);
        first.IsCompleted.Should().BeFalse();
    }

    private sealed record Parent(
        OverlayContext<int, string> Context, TextBox Editor, Task<OverlayResult<string>> Pending);

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly ServiceProvider _services;
        private readonly AsyncServiceScope _scope;
        private readonly Window _window;

        public Fixture()
        {
            _services = new ServiceCollection()
                .AddSingleton<OverlayProbe>()
                .AddScoped<PickerDependency>()
                .AddAppShellOverlays()
                .BuildServiceProvider(validateScopes: true);
            _scope = _services.CreateAsyncScope();
            Session = _scope.ServiceProvider.GetRequiredService<AppShellSession>();
            Probe = _services.GetRequiredService<OverlayProbe>();

            Host = new AppShellOverlayHost { Session = Session, Content = new Button { Content = "Open" } };
            _window = new Window { Width = 760, Height = 520, Content = Host };
            _window.Styles.Add(new FluentTheme());
            var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
            _window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
            Host.Theme = _window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
            _window.Show();
            _window.UpdateLayout();
        }

        public AppShellOverlayHost Host { get; }
        public AppShellSession Session { get; }
        public OverlayProbe Probe { get; }

        public async Task<Parent> OpenParentAsync(ModalPresentation presentation)
        {
            var editor = new TextBox();
            var opened = new TaskCompletionSource<OverlayContext<int, string>>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var pending = Session.Modals.ShowAsync<int, string>(1, context =>
            {
                opened.SetResult(context);
                return editor;
            }, presentation);
            return new Parent(await opened.Task.WaitAsync(_timeout), editor, pending);
        }

        public Task<NumberPickerModel> ReadPickerAsync() => Probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(_timeout);

        public async Task LayoutAsync() =>
            await Dispatcher.UIThread.InvokeAsync(_window.UpdateLayout, DispatcherPriority.Background);

        public async ValueTask DisposeAsync()
        {
            _window.Close();
            await _scope.DisposeAsync();
            await _services.DisposeAsync();
        }
    }
}
