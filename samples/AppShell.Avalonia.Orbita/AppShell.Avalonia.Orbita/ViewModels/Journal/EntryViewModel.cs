namespace AppShell.Avalonia.Orbita.ViewModels.Journal;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Orbita.Journal;
using global::AppShell.Avalonia.Orbita.Telemetry;

public sealed partial class EntryViewModel : ObservableObject
{
    public EntryViewModel(string time, string title, string comment, Observation? report = null)
    {
        Time = time;
        Title = title;
        Comment = comment;
        Report = report;
    }

    public string Time { get; }
    public string Title { get; }
    public string Comment { get; }
    public Observation? Report { get; }
    public string Subject => Report?.Subject ?? Fleet.Vector12.Name;
    public Spacecraft Vehicle => Report?.Vehicle ?? Fleet.Vector12;
    public bool IsMine => Report is not null;
    public bool HasChart => Report?.IncludeChart == true;
    public bool HasComment => !string.IsNullOrWhiteSpace(Comment);
    public string Recipient => Report is null ? string.Empty : JournalLabels.Name(Report.Recipient);

    [ObservableProperty] public partial bool IsExpanded { get; set; }

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;
}
