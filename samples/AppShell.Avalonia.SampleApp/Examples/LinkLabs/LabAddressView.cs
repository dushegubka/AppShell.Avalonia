namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Overlays.Registration;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

[AppShellOverlay<LabAddressViewModel>]
[DeepLink("shop://address/{address}")]
internal sealed class LabAddressView : UserControl
{
    public LabAddressView(LabAddressViewModel model)
    {
        DataContext = model;
        var address = new TextBox { Text = model.Address, Classes = { "formField" } };
        var confirm = new Button { Content = Pick("Сохранить", "Save"), Classes = { "primary" } };
        var cancel = new Button { Content = Pick("Отмена", "Cancel") };
        confirm.Click += (_, _) => model.Confirm(address.Text?.Trim() ?? string.Empty);
        cancel.Click += (_, _) => model.Cancel();
        address.TextChanged += (_, _) => confirm.IsEnabled = !string.IsNullOrWhiteSpace(address.Text);
        Content = new StackPanel
        {
            Spacing = 12,
            MinWidth = 195,
            Children =
            {
                new TextBlock { Text = Pick("Адрес доставки", "Delivery address"), Classes = { "heading" } },
                address,
                new WrapPanel { Children = { confirm, cancel } }
            }
        };
    }
}
