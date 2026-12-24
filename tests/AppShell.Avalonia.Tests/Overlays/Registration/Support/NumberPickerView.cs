namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Overlays.Registration;

[DeepLink("demo://pick/{number}")]
[AppShellOverlay<NumberPickerViewModel>]
internal sealed class NumberPickerView : UserControl
{
    public NumberPickerView(NumberPickerViewModel viewModel)
    {
        DataContext = viewModel;
        Content = new TextBox { Text = viewModel.Input.ToString(System.Globalization.CultureInfo.InvariantCulture) };
    }
}
