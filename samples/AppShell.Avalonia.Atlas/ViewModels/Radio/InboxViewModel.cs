namespace AppShell.Avalonia.Atlas.ViewModels.Radio;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class InboxViewModel : IAsyncDisposable
{
    private static readonly ShellSectionId _radio = new("radio");
    private readonly Expedition _expedition;
    private readonly INavigator _navigation;

    public InboxViewModel(Expedition expedition, INavigator navigation)
    {
        _expedition = expedition;
        _navigation = navigation;
    }

    public NavigationRegion Reader { get; } = new();

    public Task AllSignals() => _navigation.SelectSectionAsync(_radio);

    public async Task Open(Signal signal)
    {
        if (_navigation.Current.Section != _radio &&
            await _navigation.SelectSectionAsync(_radio) != NavigationResult.Completed)
        {
            return;
        }

        if (await Reader.ReplaceStackAsync(AppShellPages.Signal, signal) == NavigationResult.Completed)
        {
            _expedition.MarkRead(signal);
        }
    }

    public ValueTask DisposeAsync() => Reader.DisposeAsync();
}
