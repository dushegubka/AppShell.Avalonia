namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.State;
using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class FlightStatusViewModel : IDisposable, IRestorable<string>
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

    public string Draft { get; set; } = string.Empty;
    public string Capture() => Draft;
    public void Restore(string state) => Draft = state;

    public void Dispose() => IsDisposed = true;
}
