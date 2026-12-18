namespace AppShell.Avalonia.SampleApp.ViewModels.Documents;

using System.ComponentModel;

public sealed class DocumentSearchViewModel : INotifyPropertyChanged
{
    private const string NoMatches = "No matching documents";
    private const string Separator = "   ·   ";
    private string? _query;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string? Query
    {
        get => _query;
        set
        {
            if (_query == value)
            {
                return;
            }

            _query = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Query)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Matches)));
        }
    }

    public string Matches => string.Join(Separator, DocumentFilterDemo.MatchingNames(
        new DocumentFilters(Query?.Trim() ?? string.Empty, false)).DefaultIfEmpty(NoMatches));
}
