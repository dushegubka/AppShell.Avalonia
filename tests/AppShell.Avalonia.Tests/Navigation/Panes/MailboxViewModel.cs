namespace AppShell.Avalonia.Tests.Navigation.Panes;

using System.ComponentModel;

public sealed class MailboxViewModel : INotifyPropertyChanged
{
    public bool CanRead { get; set; } = true;
    public int? SelectedMessage { get; set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
}
