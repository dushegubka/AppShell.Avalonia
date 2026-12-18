namespace AppShell.Avalonia.Navigation.Windows;

using Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Overrides for one window type. Unset values follow the application defaults.</summary>
public sealed class WindowSessionOptions
{
    private readonly WindowSessionOptions? _defaults;
    private int? _limit;
    private TimeSpan? _duration;

    internal WindowSessionOptions(WindowSessionOptions? defaults = null)
    {
        _defaults = defaults;
    }

    public int MaxPendingNavigations
    {
        get => _limit ?? _defaults?.MaxPendingNavigations ?? NavigationQueue.DefaultLimit;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _limit = value;
        }
    }

    public TimeSpan DefaultToastDuration
    {
        get => _duration ?? _defaults?.DefaultToastDuration ?? OverlayServices.DefaultDuration;
        set
        {
            if (!ToastLifetime.IsValidDuration(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _duration = value;
        }
    }

    internal void Apply(AppShellSession session)
    {
        if (_limit is { } limit)
        {
            session.Context.Queue.Limit = limit;
        }

        if (_duration is { } duration)
        {
            session.Context.DefaultToastDuration = duration;
        }
    }
}
