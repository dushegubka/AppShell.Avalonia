namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;

[AppShellOverlay<NumberPickerViewModel>(Name = "Alternative")]
internal sealed class AlternativePickerView : UserControl
{
    public AlternativePickerView(NumberPickerViewModel viewModel)
    {
        DataContext = viewModel;
        Content = new TextBox();
    }
}
