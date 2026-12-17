namespace AppShell.Avalonia.Clinic.Views.Visit;

using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Panes;

public sealed partial class PatientPage : UserControl
{
    public static readonly StyledProperty<NavigationPane?> EditorProperty =
        AvaloniaProperty.Register<PatientPage, NavigationPane?>(nameof(Editor));

    public NavigationPane? Editor
    {
        get => GetValue(EditorProperty);
        set => SetValue(EditorProperty, value);
    }

    public PatientPage()
    {
        InitializeComponent();
    }
}
