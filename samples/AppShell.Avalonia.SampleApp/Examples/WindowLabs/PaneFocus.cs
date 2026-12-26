namespace AppShell.Avalonia.SampleApp.Examples.WindowLabs;

using System.ComponentModel;

internal sealed class PaneFocus : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    internal bool Secondary { get; private set; }

    internal void Select(bool secondary)
    {
        if (Secondary == secondary) return;
        Secondary = secondary;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Secondary)));
    }
}
