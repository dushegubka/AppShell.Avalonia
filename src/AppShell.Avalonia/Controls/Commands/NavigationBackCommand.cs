namespace AppShell.Avalonia.Controls.Commands;

using global::AppShell.Avalonia.Notifications;
using System.Windows.Input;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using Overflow;

internal sealed class NavigationBackCommand : ICommand
{
    private readonly AppShell _shell;
    private bool _executing;
    private TopLevel? _host;

    public NavigationBackCommand(AppShell shell)
    {
        _shell = shell;
    }

    public event EventHandler? CanExecuteChanged;
    public bool IsExecuting => _executing;
    public bool CanExecute(object? parameter) => !_executing && _shell.ShellNavigation.CanGoBack;

    internal void Observe(TopLevel? host)
    {
        if (_host is not null)
        {
            _host.BackRequested -= OnSystemBack;
        }

        _host = host;
        if (host is not null)
        {
            host.BackRequested += OnSystemBack;
        }
    }

    private void OnSystemBack(object? sender, RoutedEventArgs e)
    {
        if (e.Handled || !_shell.HandleSystemBack || !_shell.IsEffectivelyVisible || !_shell.IsEffectivelyEnabled)
        {
            return;
        }

        if ((_shell.ItemsPanelRoot as NavigationOverflowPanel)?.TryDismiss() == true ||
            _shell.AttachedSession?.Overlays.TryDismissTop() == true)
        {
            e.Handled = true;
            return;
        }

        if (IsExecuting || CanExecute(null))
        {
            e.Handled = true;
            Execute(null);
        }
    }

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
        {
            return;
        }

        _executing = true;
        Invalidate();
        try
        {
            await _shell.ShellNavigation.GoBackAsync();
        }
        catch (Exception exception)
        {
            _shell.ReportNavigationFailure(exception);
        }
        finally
        {
            _executing = false;
            Invalidate();
        }
    }

    public void Invalidate() => ObserverDelivery.Notify(CanExecuteChanged, this);
}
