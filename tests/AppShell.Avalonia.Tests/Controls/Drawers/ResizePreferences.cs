namespace AppShell.Avalonia.Tests.Controls.Drawers;

using System.ComponentModel;
using global::AppShell.Avalonia.Controls;

public sealed class ResizePreferences : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public DrawerResizeIndicator GripMode
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(GripMode)));
        }
    }
}
