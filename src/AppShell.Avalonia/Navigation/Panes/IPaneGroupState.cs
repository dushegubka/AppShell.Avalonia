namespace AppShell.Avalonia.Navigation.Panes;

using System.Windows.Input;

/// <summary>Selection and Back for a group measured and populated by its parent panel.</summary>
public interface IPaneGroupState
{
    IPaneState Primary { get; }
    ICommand BackCommand { get; }
}
