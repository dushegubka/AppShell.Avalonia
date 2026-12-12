namespace AppShell.Avalonia.Tests.Navigation;

using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;

public sealed partial class GuardedPage : ContentPage
{
    public static readonly StyledProperty<ICommand?> LeaveCommandProperty =
        AvaloniaProperty.Register<GuardedPage, ICommand?>(nameof(LeaveCommand));

    public GuardedPage()
    {
        InitializeComponent();
    }

    public ICommand? LeaveCommand
    {
        get => GetValue(LeaveCommandProperty);
        set => SetValue(LeaveCommandProperty, value);
    }
}
