namespace AppShell.Avalonia.Tests.Overlays.Registration;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;

public sealed class GeneratedOverlayTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RegisteredDialog_ScopeStaysAliveUntilExitCompletesOrHostDetaches(bool detach)
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var transition = new PausedExit();
        fixture.Host.DialogTransition = transition;
        var shown = fixture.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 42);
        var viewModel = await WaitForViewModelAsync(services.GetRequiredService<OverlayProbe>(), shown);
        await fixture.LayoutAsync();
        var view = Assert.IsType<NumberPickerView>(fixture.Host.Dialog!.Content);
        try
        {
            viewModel.Accept();
            await fixture.LayoutAsync();
            Assert.True(transition.Started);
            Assert.Equal("42", Assert.IsType<OverlayResult<string>.Completed>(
                await shown.WaitAsync(TimeSpan.FromSeconds(2))).Value);
            Assert.True(view.IsAttachedToVisualTree());
            Assert.False(viewModel.Dependency.IsDisposed);
            if (detach)
            {
                fixture.Window.Content = null;
            }
            else
            {
                transition.Release.TrySetResult();
            }

            await viewModel.Dependency.Disposed.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(view.IsAttachedToVisualTree());
        }
        finally
        {
            transition.Release.TrySetResult();
        }
    }

    private sealed class PausedExit : IPageTransition
    {
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool Started { get; private set; }

        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            if (to is not null)
            {
                return Task.CompletedTask;
            }

            Started = true;
            return Release.Task.WaitAsync(cancellationToken);
        }
    }

    [AvaloniaTheory]
    [InlineData(GeneratedOverlaySurface.Dialog)]
    [InlineData(GeneratedOverlaySurface.BottomSheet)]
    [InlineData(GeneratedOverlaySurface.Popup)]
    [InlineData(GeneratedOverlaySurface.Toast)]
    public async Task GeneratedTarget_UsesTheSameTypedContractAcrossPresentations(GeneratedOverlaySurface surface)
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var probe = services.GetRequiredService<OverlayProbe>();

        var shown = surface switch
        {
            GeneratedOverlaySurface.Dialog => fixture.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 42),
            GeneratedOverlaySurface.BottomSheet => fixture.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 42,
                ModalPresentation.BottomSheet),
            GeneratedOverlaySurface.Popup => fixture.Session.Popups.ShowAsync(fixture.Anchor,
                AppShellOverlays.NumberPicker, 42),
            _ => fixture.Session.Toasts.ShowAtAsync(new Point(14, 18), AppShellOverlays.NumberPicker, 42)
        };

        var viewModel = await WaitForViewModelAsync(probe, shown);
        Assert.Equal(42, viewModel.Input);
        Assert.False(viewModel.Dependency.IsDisposed);
        bool? detachedWithLiveScope = null;
        if (surface is GeneratedOverlaySurface.Dialog or GeneratedOverlaySurface.BottomSheet)
        {
            var presentation = surface == GeneratedOverlaySurface.Dialog
                ? fixture.Host.Dialog
                : fixture.Host.BottomSheet;
            var view = Assert.IsType<NumberPickerView>(presentation!.Content);
            Assert.Same(viewModel, view.DataContext);
            await fixture.LayoutAsync();
            Assert.True(view.IsAttachedToVisualTree());
            view.DetachedFromVisualTree += (_, _) => detachedWithLiveScope = !viewModel.Dependency.IsDisposed;
        }

        viewModel.Accept();

        Assert.Equal("42", Assert.IsType<OverlayResult<string>.Completed>(
            await shown.WaitAsync(TimeSpan.FromSeconds(5))).Value);
        Assert.True(viewModel.Dependency.IsDisposed);
        if (surface is GeneratedOverlaySurface.Dialog or GeneratedOverlaySurface.BottomSheet)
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
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new GeneratedOverlayFixture(services);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var mode = new ModalPresentation.AnchoredAdaptive(fixture.Anchor, 650, ModalPlacement.BottomSheet);
        var shown = fixture.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 42, mode);
        var viewModel = await WaitForViewModelAsync(services.GetRequiredService<OverlayProbe>(), shown);
        await fixture.LayoutAsync();
        var view = Assert.Single(fixture.Window.GetVisualDescendants().OfType<NumberPickerView>());

        fixture.Window.Width = 480;
        await fixture.LayoutAsync();

        Assert.Same(view, fixture.Host.BottomSheet!.Content);
        Assert.Same(viewModel, view.DataContext);
        Assert.True(view.IsAttachedToVisualTree());
        Assert.False(viewModel.Dependency.IsDisposed);
        viewModel.Accept();

        var completed = Assert.IsType<OverlayResult<string>.Completed>(await shown.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("42", completed.Value);
        Assert.False(view.IsAttachedToVisualTree());
        Assert.True(viewModel.Dependency.IsDisposed);
    }

    [AvaloniaFact]
    public async Task GeneratedTarget_ConcurrentWindowsKeepTheirInputAndScopeSeparate()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var first = new GeneratedOverlayFixture(services, withNavigation: true);
        await using var second = new GeneratedOverlayFixture(services, withNavigation: true);
        var probe = services.GetRequiredService<OverlayProbe>();
        var one = first.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 1);
        var firstViewModel = await WaitForViewModelAsync(probe, one);
        var two = second.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 2);
        var secondViewModel = await WaitForViewModelAsync(probe, two);
        Assert.Same(firstViewModel, Assert.IsType<NumberPickerView>(first.Host.Dialog!.Content).DataContext);
        Assert.Same(secondViewModel, Assert.IsType<NumberPickerView>(second.Host.Dialog!.Content).DataContext);

        Assert.NotSame(firstViewModel.Dependency, secondViewModel.Dependency);
        Assert.Equal(NavigationResult.Completed,
            await firstViewModel.Navigation.PushViewModelAsync("First window page"));
        Assert.Equal("First window page", first.Session.Navigation.Current.CurrentContent);
        Assert.NotEqual(first.Session.Navigation.Current.CurrentContent,
            second.Session.Navigation.Current.CurrentContent);
        firstViewModel.Accept();

        Assert.Equal("1",
            Assert.IsType<OverlayResult<string>.Completed>(await one.WaitAsync(TimeSpan.FromSeconds(5))).Value);
        Assert.True(firstViewModel.Dependency.IsDisposed);
        Assert.False(secondViewModel.Dependency.IsDisposed);
        Assert.False(two.IsCompleted);

        second.Host.Dialog!.DismissCommand.Execute(null);
        Assert.Equal(OverlayDismissal.Dismissed,
            Assert.IsType<OverlayResult<string>.Closed>(await two.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
        Assert.True(secondViewModel.Dependency.IsDisposed);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AcceptedResult_ReturnsWhileSessionTracksPendingScopeCleanup(bool bottomSheet)
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddSingleton<PickerReleaseGate>()
            .AddScoped<PickerDependency>()
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var gate = services.GetRequiredService<PickerReleaseGate>();
        var shown = fixture.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 42,
            bottomSheet ? ModalPresentation.BottomSheet : ModalPresentation.Dialog);
        var viewModel = await WaitForViewModelAsync(services.GetRequiredService<OverlayProbe>(), shown);
        await fixture.LayoutAsync();

        try
        {
            viewModel.Accept();
            await gate.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal("42", Assert.IsType<OverlayResult<string>.Completed>(
                await shown.WaitAsync(TimeSpan.FromSeconds(2))).Value);
            Assert.False(viewModel.Dependency.IsDisposed);
        }
        finally
        {
            gate.Release.TrySetResult();
        }

        await fixture.Session.DisposeAsync();
        Assert.True(viewModel.Dependency.IsDisposed);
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
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var probe = services.GetRequiredService<OverlayProbe>();
        var gate = services.GetRequiredService<PickerReleaseGate>();
        var shown = fixture.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 42,
            bottomSheet ? ModalPresentation.BottomSheet : ModalPresentation.Dialog);
        var viewModel = await WaitForViewModelAsync(probe, shown);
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
            Assert.False(viewModel.Dependency.IsDisposed);
        }
        finally
        {
            gate.Release.TrySetResult();
        }

        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(OverlayDismissal.HostClosed, Assert.IsType<OverlayResult<string>.Closed>(await shown).Reason);
        Assert.True(viewModel.Dependency.IsDisposed);
    }

    [AvaloniaFact]
    public async Task GeneratedTarget_WhenTheViewCannotBeCreated_DisposesTheScope()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddScoped<NumberPickerView>(static provider =>
            {
                _ = provider.GetRequiredService<NumberPickerViewModel>();
                throw new InvalidOperationException();
            })
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var probe = services.GetRequiredService<OverlayProbe>();

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await fixture.Session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 5));

        Assert.True(probe.Opened.Reader.TryRead(out var viewModel));
        Assert.True(viewModel.Dependency.IsDisposed);
        Assert.Null(fixture.Host.Dialog);
    }

    private static async Task<NumberPickerViewModel> WaitForViewModelAsync(OverlayProbe probe,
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
}
