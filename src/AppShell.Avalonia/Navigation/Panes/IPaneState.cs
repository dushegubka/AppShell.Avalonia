namespace AppShell.Avalonia.Navigation.Panes;

using System.ComponentModel;
using System.Windows.Input;

/// <summary>Observable state of a panel child. Set availability with Pane.IsAvailable on the child.</summary>
public interface IPaneState : INotifyPropertyChanged
{
    double MinSharedWidth { get; }
    bool IsAvailable { get; }
    bool IsVisible { get; }
    bool IsSelected { get; }
    bool IsShared { get; }
    ICommand SelectCommand { get; }
    void Select();
}
