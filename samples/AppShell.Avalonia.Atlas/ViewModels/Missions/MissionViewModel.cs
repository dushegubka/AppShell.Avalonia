namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using System.ComponentModel;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class MissionViewModel : Bindable, IDisposable
{
    private readonly Expedition _expedition;
    private readonly INavigator _navigation;
    private readonly int _id;
    private bool _editing;

    public MissionViewModel(PageContext<int> context, Expedition expedition, INavigator navigation)
    {
        _id = context.Input;
        _expedition = expedition;
        _navigation = navigation;
        _expedition.PropertyChanged += OnUpdated;
    }

    public Mission Mission => _expedition.GetMission(_id);
    public Task Back() => _navigation.GoBackAsync();

    public async Task WriteReport()
    {
        var original = Mission;
        if (_editing || original.IsComplete)
        {
            return;
        }

        _editing = true;
        try
        {
            var result = await _navigation.PushForResultAsync(AppShellPages.Report, original);
            if (result is not ShellPageResult<string>.Completed submitted || !ReferenceEquals(original, Mission))
            {
                return;
            }

            var filed = _expedition.FileReport(original, submitted.Value);
            var undo = await _navigation.Toasts.ShowAsync(AppShellOverlays.Undo, filed.Plan.Title,
                duration: TimeSpan.FromSeconds(8));
            if (undo is OverlayResult<bool>.Completed { Value: true })
            {
                _expedition.UndoReport(filed);
            }
        }
        finally
        {
            _editing = false;
        }
    }

    private void OnUpdated(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(Expedition.ActiveCount))
        {
            Notify(nameof(Mission));
        }
    }

    public void Dispose() => _expedition.PropertyChanged -= OnUpdated;
}
