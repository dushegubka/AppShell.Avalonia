namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using global::AppShell.Avalonia.Overlays;
using global::Avalonia.Controls;

[AppShellOverlay<NumberPickerModel>]
internal sealed class NumberPickerView : UserControl
{
    public NumberPickerView(NumberPickerModel model)
    {
        DataContext = model;
        Content = new TextBox { Text = model.Input.ToString(System.Globalization.CultureInfo.InvariantCulture) };
    }
}
