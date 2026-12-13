namespace AppShell.Avalonia.SampleApp.ViewModels.Navigation;

using System.ComponentModel;
using global::AppShell.Avalonia.Navigation.Events;

/// <summary>Retain only text for the last two transitions, never a page or an exception.</summary>
public sealed class NavigationEventsViewModel : INotifyPropertyChanged, IDisposable
{
    private const string Waiting = "Open a document or switch sections to see events here.";
    private const string Placeholder = "—";
    private const string Change = "{0}  →  {1}";
    private const string Page = "{0}  ·  page #{1}";
    private const string Summary = "{0}    {1}    {2}";

    private readonly IDisposable _subscription;
    private int _count;

    public NavigationEventsViewModel(INavigationEvents events)
    {
        _subscription = events.Subscribe<ShellNavigationEvent>(OnNavigation);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public string Latest { get; private set; } = Waiting;
    public string Previous { get; private set; } = string.Empty;

    private void OnNavigation(ShellNavigationEvent change)
    {
        if (_count != 0)
        {
            Previous = Latest;
        }

        Latest = string.Format(Summary, ++_count, change.GetType().Name, Describe(change));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }

    private static string Describe(ShellNavigationEvent change) => change switch
    {
        PagePushed pushed => Describe(pushed.Current),
        PagePopped popped => Describe(popped.Removed),
        PageReplaced replaced => Describe(replaced.Current),
        PageRemoved removed => Describe(removed.Removed),
        ModalPagePushed pushed => Describe(pushed.Current),
        ModalPagePopped popped => Describe(popped.Removed),
        SectionChanged selected => string.Format(Change, selected.Previous?.Value ?? Placeholder,
            selected.Current?.Value ?? Placeholder),
        SectionReselected selected => selected.Section?.Value ?? Placeholder,
        SectionReset reset => reset.Section?.Value ?? Placeholder,
        NavigationRejected rejected => rejected.Result.ToString(),
        NavigationFailed failed => failed.Error.GetType().Name,
        _ => Placeholder
    };

    private static string Describe(PageDestination page) =>
        string.Format(Page, page.Section?.Value ?? Placeholder, page.InstanceId.Value);

    public void Dispose() => _subscription.Dispose();
}
