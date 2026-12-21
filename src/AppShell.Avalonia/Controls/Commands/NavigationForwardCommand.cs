namespace AppShell.Avalonia.Controls.Commands;

using System.Windows.Input;
using Navigation.Regions;
using Notifications;

internal sealed class NavigationForwardCommand : ICommand
{
    private readonly Func<NavigationRegion?> _getRegion;
    private bool _executing;
    private bool _available;

    internal NavigationForwardCommand(Func<NavigationRegion?> getRegion)
    {
        _getRegion = getRegion;
        _available = CanExecute(null);
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => !_executing && _getRegion()?.CanExecuteForward == true;

    public void Execute(object? parameter)
    {
        if (!_executing && _getRegion() is { CanExecuteForward: true, Session.AttachedShell: { } host } region)
        {
            _ = ExecuteAsync(region, host);
        }
    }

    internal void Invalidate()
    {
        var available = CanExecute(null);
        if (_available == available)
        {
            return;
        }

        _available = available;
        ObserverDelivery.Notify(CanExecuteChanged, this);
    }

    private async Task ExecuteAsync(NavigationRegion region, AppShell host)
    {
        _executing = true;
        Invalidate();
        try
        {
            await region.GoForwardAsync();
        }
        catch (Exception exception)
        {
            host.ReportNavigationFailure(exception);
        }
        finally
        {
            _executing = false;
            Invalidate();
        }
    }
}
