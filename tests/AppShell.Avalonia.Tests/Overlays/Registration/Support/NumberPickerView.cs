namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Overlays.Registration;

[DeepLink("demo://pick/{number}")]
[AppShellOverlay<NumberPickerModel>]
internal sealed class NumberPickerView : UserControl
{
    public NumberPickerView(NumberPickerModel model)
    {
        DataContext = model;
        Content = new TextBox { Text = model.Input.ToString(System.Globalization.CultureInfo.InvariantCulture) };
    }
}
