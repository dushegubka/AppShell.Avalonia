namespace AppShell.Avalonia.Tests.Overlays;

using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Channels;

public sealed class GeneratedOverlayTests
{
    public enum Surface
    {
        Dialog,
        BottomSheet,
        Popup,
        Toast
    }

    [AvaloniaTheory]
    [InlineData(Surface.Dialog)]
    [InlineData(Surface.BottomSheet)]
    [InlineData(Surface.Popup)]
    [InlineData(Surface.Toast)]
    public async Task GeneratedTarget_UsesTheSameTypedContractAcrossPresentations(Surface surface)
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShellOverlays()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new Fixture(services);
        var probe = services.GetRequiredService<OverlayProbe>();

        var shown = surface switch
        {
            Surface.Dialog => fixture.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 42),
            Surface.BottomSheet => fixture.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 42,
                ModalPresentation.BottomSheet),
            Surface.Popup => fixture.Session.Popups.ShowAsync(fixture.Anchor, AppShellOverlays.NumberPicker, 42),
            _ => fixture.Session.Toasts.ShowAtAsync(new Point(14, 18), AppShellOverlays.NumberPicker, 42)
        };

        var model = await WaitForModelAsync(probe, shown);
        Assert.Equal(42, model.Input);
        Assert.False(model.Dependency.IsDisposed);
        bool? detachedWithLiveScope = null;
        if (surface is Surface.Dialog or Surface.BottomSheet)
        {
            var presentation = surface == Surface.Dialog ? fixture.Host.Dialog : fixture.Host.BottomSheet;
            var view = Assert.IsType<NumberPickerView>(presentation!.Content);
            Assert.Same(model, view.DataContext);
            await fixture.LayoutAsync();
            Assert.True(view.IsAttachedToVisualTree());
            view.DetachedFromVisualTree += (_, _) => detachedWithLiveScope = !model.Dependency.IsDisposed;
        }

        model.Accept();

        Assert.Equal("42", Assert.IsType<OverlayResult<string>.Completed>(
            await shown.WaitAsync(TimeSpan.FromSeconds(5))).Value);
        Assert.True(model.Dependency.IsDisposed);
        if (surface is Surface.Dialog or Surface.BottomSheet)
        {
            Assert.True(detachedWithLiveScope);
        }
    }

    [AvaloniaFact]
    public async Task GeneratedAdaptivePopup_KeepsTheScopeOnResizeAndReleasesItAfterSaving()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShellOverlays()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new Fixture(services);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var mode = new ModalPresentation.AnchoredAdaptive(fixture.Anchor, 650, ModalPlacement.BottomSheet);
        var shown = fixture.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 42, mode);
        var model = await WaitForModelAsync(services.GetRequiredService<OverlayProbe>(), shown);
        await fixture.LayoutAsync();
        var view = Assert.Single(fixture.Window.GetVisualDescendants().OfType<NumberPickerView>());

        fixture.Window.Width = 480;
        await fixture.LayoutAsync();

        Assert.Same(view, fixture.Host.BottomSheet!.Content);
        Assert.Same(model, view.DataContext);
        Assert.True(view.IsAttachedToVisualTree());
        Assert.False(model.Dependency.IsDisposed);
        model.Accept();

        var completed = Assert.IsType<OverlayResult<string>.Completed>(await shown.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("42", completed.Value);
        Assert.False(view.IsAttachedToVisualTree());
        Assert.True(model.Dependency.IsDisposed);
    }

    [AvaloniaFact]
    public async Task GeneratedTarget_ConcurrentWindowsKeepTheirInputAndScopeSeparate()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShellOverlays()
            .BuildServiceProvider(validateScopes: true);
        await using var first = new Fixture(services, withNavigation: true);
        await using var second = new Fixture(services, withNavigation: true);
        var probe = services.GetRequiredService<OverlayProbe>();
        var one = first.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 1);
        var firstModel = await WaitForModelAsync(probe, one);
        var two = second.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 2);
        var secondModel = await WaitForModelAsync(probe, two);
        Assert.Same(firstModel, Assert.IsType<NumberPickerView>(first.Host.Dialog!.Content).DataContext);
        Assert.Same(secondModel, Assert.IsType<NumberPickerView>(second.Host.Dialog!.Content).DataContext);

        Assert.NotSame(firstModel.Dependency, secondModel.Dependency);
        Assert.Equal(NavigationResult.Completed, await firstModel.Navigation.PushViewModelAsync("First window page"));
        Assert.Equal("First window page", first.Session.Navigation.Current.CurrentContent);
        Assert.NotEqual(first.Session.Navigation.Current.CurrentContent,
            second.Session.Navigation.Current.CurrentContent);
        firstModel.Accept();

        Assert.Equal("1",
            Assert.IsType<OverlayResult<string>.Completed>(await one.WaitAsync(TimeSpan.FromSeconds(5))).Value);
        Assert.True(firstModel.Dependency.IsDisposed);
        Assert.False(secondModel.Dependency.IsDisposed);
        Assert.False(two.IsCompleted);

        second.Host.Dialog!.DismissCommand.Execute(null);
        Assert.Equal(OverlayDismissal.Dismissed,
            Assert.IsType<OverlayResult<string>.Closed>(await two.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
        Assert.True(secondModel.Dependency.IsDisposed);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisposingTheSession_WaitsForRegisteredOverlayScopeCleanup(bool bottomSheet)
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddSingleton<PickerReleaseGate>()
            .AddScoped<PickerDependency>()
            .AddAppShellOverlays()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new Fixture(services);
        var probe = services.GetRequiredService<OverlayProbe>();
        var gate = services.GetRequiredService<PickerReleaseGate>();
        var shown = fixture.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 42,
            bottomSheet ? ModalPresentation.BottomSheet : ModalPresentation.Dialog);
        var model = await WaitForModelAsync(probe, shown);
        if (bottomSheet)
        {
            await fixture.LayoutAsync();
            var pane = fixture.Host.GetVisualDescendants().OfType<Panel>().Single(panel =>
                panel.Name == "PART_PaneRoot" && panel.IsEffectivelyVisible && panel.TemplatedParent is SplitView);
            pane.Transitions =
            [
                new DoubleTransition
                {
                    Property = Layoutable.HeightProperty,
                    Duration = TimeSpan.FromMinutes(1)
                }
            ];
        }

        var closing = fixture.Session.DisposeAsync().AsTask();
        try
        {
            await gate.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(closing.IsCompleted);
            Assert.False(model.Dependency.IsDisposed);
        }
        finally
        {
            gate.Release.TrySetResult();
        }

        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(OverlayDismissal.HostClosed, Assert.IsType<OverlayResult<string>.Closed>(await shown).Reason);
        Assert.True(model.Dependency.IsDisposed);
    }

    [AvaloniaFact]
    public async Task GeneratedTarget_WhenTheViewCannotBeCreated_DisposesTheScope()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddScoped<NumberPickerView>(static provider =>
            {
                _ = provider.GetRequiredService<NumberPickerModel>();
                throw new InvalidOperationException();
            })
            .AddAppShellOverlays()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new Fixture(services);
        var probe = services.GetRequiredService<OverlayProbe>();

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await fixture.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 5));

        Assert.True(probe.Opened.Reader.TryRead(out var model));
        Assert.True(model.Dependency.IsDisposed);
        Assert.Null(fixture.Host.Dialog);
    }

    private static async Task<NumberPickerModel> WaitForModelAsync(OverlayProbe probe,
        Task<OverlayResult<string>> result)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var opened = probe.Opened.Reader.ReadAsync(timeout.Token).AsTask();
        if (await Task.WhenAny(opened, result) == result)
        {
            Assert.Fail($"The overlay closed before creating its ViewModel: {await result}");
        }

        return await opened;
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly AsyncServiceScope _scope;
        private readonly Window _window;

        public Fixture(IServiceProvider services, bool withNavigation = false)
        {
            _scope = services.CreateAsyncScope();
            Session = _scope.ServiceProvider.GetRequiredService<AppShellSession>();
            var anchor = new Button
                { Content = "Anchor", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left };
            AppShellOverlayHost.SetPopupAnchor(anchor, Anchor.Value);
            Host = new AppShellOverlayHost { Session = Session, Content = anchor };
            _window = new Window { Width = 480, Height = 400, Content = Host };
            _window.Styles.Add(new FluentTheme());
            var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
            _window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
            Host.Theme = Assert.IsType<ControlTheme>(_window.FindResource(typeof(AppShellOverlayHost)));
            if (withNavigation)
            {
                var shell = new AppShell { Session = Session };
                shell.Items.Add(new ShellSection
                    { Content = new ContentPage { Content = anchor }, PageTransition = null });
                shell.Theme = Assert.IsType<ControlTheme>(_window.FindResource(typeof(TabControl)));
                Host.Content = shell;
            }

            _window.Show();
            _window.UpdateLayout();
        }

        public AppShellOverlayHost Host { get; }
        public Window Window => _window;
        public AppShellSession Session { get; }
        public PopupAnchorId Anchor { get; } = new("test-picker");

        public async Task LayoutAsync() =>
            await Dispatcher.UIThread.InvokeAsync(_window.UpdateLayout, DispatcherPriority.Background);

        public async ValueTask DisposeAsync()
        {
            _window.Close();
            await _scope.DisposeAsync();
        }
    }
}

internal sealed class OverlayProbe
{
    public Channel<NumberPickerModel> Opened { get; } = Channel.CreateUnbounded<NumberPickerModel>();
}

internal sealed class PickerReleaseGate
{
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

internal sealed class PickerDependency : IAsyncDisposable
{
    private readonly PickerReleaseGate? _gate;

    public PickerDependency(PickerReleaseGate? gate = null)
    {
        _gate = gate;
    }

    public bool IsDisposed { get; private set; }

    public async ValueTask DisposeAsync()
    {
        if (_gate is { } gate)
        {
            gate.Started.TrySetResult();
            await gate.Release.Task;
        }

        IsDisposed = true;
    }
}

internal sealed class NumberPickerModel
{
    private readonly OverlayContext<int, string> _context;

    public NumberPickerModel(OverlayContext<int, string> context, PickerDependency dependency, OverlayProbe probe,
        IAppShellViewModelNavigation navigation)
    {
        _context = context;
        Dependency = dependency;
        Navigation = navigation;
        probe.Opened.Writer.TryWrite(this);
    }

    internal OverlayContext<int, string> Context => _context;
    public int Input => _context.Input;
    public PickerDependency Dependency { get; }
    public IAppShellViewModelNavigation Navigation { get; }

    public void Accept() => _context.Complete(Input.ToString(System.Globalization.CultureInfo.InvariantCulture));
}

[AppShellOverlay<NumberPickerModel>]
internal sealed class NumberPickerView : UserControl
{
    public NumberPickerView(NumberPickerModel model)
    {
        DataContext = model;
        Content = new TextBox { Text = model.Input.ToString(System.Globalization.CultureInfo.InvariantCulture) };
    }
}
