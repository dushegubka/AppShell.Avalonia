namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class FlightStatusViewModel : IDisposable
{
    private readonly PageContext<int> _input;

    public FlightStatusViewModel(PageContext<int> input, INavigator navigation)
    {
        _input = input;
        Navigation = navigation;
    }

    public int FlightNumber => _input.Input;
    public INavigator Navigation { get; }
    public bool IsDisposed { get; private set; }

    public void Dispose() => IsDisposed = true;
}
