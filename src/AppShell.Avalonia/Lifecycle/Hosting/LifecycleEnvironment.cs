namespace AppShell.Avalonia.Lifecycle.Hosting;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Threading;

internal sealed class LifecycleEnvironment : IDisposable
{
    private readonly Action _refresh;
    private IActivatableLifetime? _lifetime;
    private TopLevel? _topLevel;
    private bool _background;

    internal LifecycleEnvironment(Action refresh)
    {
        _refresh = refresh;
    }

    internal LifecycleState State => new()
    {
        IsBackground = _background,
        IsWindowActive = _topLevel is WindowBase window ? window.IsActive : _topLevel is not null && !_background
    };

    internal void Observe(TopLevel? topLevel)
    {
        if (ReferenceEquals(topLevel, _topLevel))
        {
            return;
        }

        if (_topLevel is WindowBase previous)
        {
            previous.Activated -= OnFocusChanged;
            previous.Deactivated -= OnFocusChanged;
        }

        _topLevel = topLevel;
        if (topLevel is WindowBase window)
        {
            window.Activated += OnFocusChanged;
            window.Deactivated += OnFocusChanged;
        }

        if (topLevel is not null && _lifetime is null &&
            Application.Current?.TryGetFeature<IActivatableLifetime>() is { } lifetime)
        {
            _lifetime = lifetime;
            lifetime.Activated += OnActivated;
            lifetime.Deactivated += OnDeactivated;
        }
    }

    private void OnFocusChanged(object? sender, EventArgs args) => _refresh();

    private void OnActivated(object? sender, ActivatedEventArgs args) => UpdateBackground(args, false);
    private void OnDeactivated(object? sender, ActivatedEventArgs args) => UpdateBackground(args, true);

    private void UpdateBackground(ActivatedEventArgs args, bool background)
    {
        if (args.Kind != ActivationKind.Background || _lifetime is null)
        {
            return;
        }

        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => UpdateBackground(args, background));
            return;
        }

        _background = background;
        _refresh();
    }

    public void Dispose()
    {
        Observe(null);
        if (_lifetime is { } lifetime)
        {
            lifetime.Activated -= OnActivated;
            lifetime.Deactivated -= OnDeactivated;
            _lifetime = null;
        }
    }
}
