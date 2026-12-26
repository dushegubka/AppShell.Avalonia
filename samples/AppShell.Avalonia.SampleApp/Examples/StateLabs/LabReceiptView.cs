namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::Avalonia.Controls;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellView<LabReceipt>]
internal sealed class LabReceiptView : UserControl
{
    public LabReceiptView(LabReceipt receipt)
    {
        DataContext = receipt;
        Content = LabUi.Panel(
            LabUi.Heading(Pick("Приёмка оборудования", "Equipment intake")),
            LabUi.Label(Pick("Серийный номер", "Serial number")),
            LabUi.Heading(receipt.Number));
    }
}
