namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Registration;

internal sealed class FlightStatusViewModel : IDisposable
{
    private readonly ShellPageInput<int> _input;

    public FlightStatusViewModel(ShellPageInput<int> input, IAppShellViewModelNavigation navigation)
    {
        _input = input;
        Navigation = navigation;
    }

    public int FlightNumber => _input.Value;
    public IAppShellViewModelNavigation Navigation { get; }
    public bool IsDisposed { get; private set; }

    public void Dispose() => IsDisposed = true;
}
