namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;

[AppShellOverlay<NumberPickerModel>(Name = "Alternative")]
internal sealed class AlternativePickerView : UserControl
{
    public AlternativePickerView(NumberPickerModel model)
    {
        DataContext = model;
        Content = new TextBox();
    }
}
