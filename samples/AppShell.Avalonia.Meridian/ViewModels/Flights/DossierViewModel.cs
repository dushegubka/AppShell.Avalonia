namespace AppShell.Avalonia.Meridian.ViewModels.Flights;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;
using System.ComponentModel;

public sealed class DossierViewModel : Bindable, IDisposable
{
    private readonly INavigator _navigation;
    private readonly DispatchBoard _board;
    private readonly int _id;

    public DossierViewModel(PageContext<int> context, DispatchBoard board, INavigator navigation)
    {
        _board = board;
        _navigation = navigation;
        _id = context.Input;
        _board.PropertyChanged += OnUpdated;
    }

    public Flight Flight => _board.Snapshot.Get(_id);
    public IEnumerable<Message> Thread => _board.Messages.Where(entry => entry.FlightId == _id);
    public Task Back() => _navigation.GoBackAsync();

    public async Task Reply()
    {
        var result = await _navigation.PushForResultAsync(AppShellPages.Note, Flight);
        if (result is ShellPageResult<string>.Completed accepted)
        {
            _board.Send(_id, accepted.Value);
        }
    }

    private void OnUpdated(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(DispatchBoard.Messages))
        {
            Notify(nameof(Thread));
        }
        else if (args.PropertyName == nameof(DispatchBoard.Snapshot))
        {
            Notify(nameof(Flight));
        }
    }

    public void Dispose() => _board.PropertyChanged -= OnUpdated;
}
