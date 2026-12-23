namespace AppShell.Avalonia.Controls.Layouts;

using System.Windows.Input;
using global::Avalonia.Controls;

/// <summary>Shared presentation input. Only AppShell routes selection through page guards.</summary>
internal interface INavigationMenu
{
    TabControl Control { get; }
    NavigationMenuHost? Host { get; }
    NavigationLayout? CurrentLayout { get; }
    NavigationMenu? NavigationMenu { get; }
    NavigationLabels NavigationLabels { get; }
    bool IsNavigationFloating { get; }
    bool IsNavigationEffectivelyVisible { get; }
    int CommittedIndex { get; }
    ICommand SelectItemCommand { get; }
}
