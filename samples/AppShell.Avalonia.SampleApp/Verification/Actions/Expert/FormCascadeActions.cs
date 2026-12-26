namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::AppShell.Avalonia.Overlays.Hosting;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Headless;

internal static class FormCascadeActions
{
    internal static void Verify(DemoProbe ui)
    {
        var host = ui.All<AppShellOverlayHost>().Single();
        OpenCard();
        ui.Click("Edit name");
        var name = ui.All<TextBox>().Single();
        ui.Enter(name, "  ");
        ui.Wait(() => !ui.Button("Apply name").IsEffectivelyEnabled, "An empty recipient can be submitted");
        ui.Enter(name, "  Iris  ");
        ui.Wait(() => ui.Button("Apply name").IsEffectivelyEnabled, "A valid name remained blocked");
        ui.Click("Apply name");
        Expect("Card · Iris");
        ui.Click("Confirm recipient");
        Expect("Courier · Iris");
        ui.Click("Confirm delivery");
        Expect("Order draft · Iris");
        ui.Click("Place order");
        ui.Wait(() => !host.HasModal && ui.Has("Recipient · Iris"), "The order did not receive the confirmed name");

        OpenCard();
        ui.Click("Edit name");
        ui.Enter(ui.All<TextBox>().Single(), "Discard me");
        CancelStep("4 / 4   Recipient name", "Apply name");
        Expect("Card · Iris");
        ui.Click("Edit name");
        ui.Enter(ui.All<TextBox>().Single(), "Olivia");
        ui.Click("Apply name");
        Expect("Card · Olivia");
        CancelStep("Card · Olivia", "Edit name");
        CancelStep("Courier · Iris", "Recipient card");
        CancelStep("Order draft · Iris", "Delivery method");
        ui.Wait(() => !host.HasModal && ui.Has("Recipient · Iris"), "Cancel changed the committed order");

        OpenCard();
        ui.Click("Edit name");
        ui.Enter(ui.All<TextBox>().Single(), "Lou");
        ui.Click("Apply name");
        Expect("Card · Lou");
        ui.Click("Confirm recipient");
        Expect("Courier · Lou");
        ui.Click("Confirm delivery");
        Expect("Order draft · Lou");
        ui.Click("Cancel");
        ui.Wait(() => !host.HasModal && ui.Has("Recipient · Iris"), "A cancelled order leaked its nested changes");

        void CancelStep(string value, string openChild)
        {
            Expect(value);
            ui.Wait(() => ui.Button(openChild).IsEffectivelyEnabled,
                $"Waiting for restored controls: {value}");
            ui.Pump(300);
            var cancel = ui.Button("Cancel");
            ui.Wait(() => cancel.IsEffectivelyEnabled && cancel.Bounds.Width > 0 && cancel.Bounds.Height > 0,
                $"Not ready: {value}");
            ui.Expect(cancel.Focus(NavigationMethod.Tab) && cancel.IsFocused, "Cancel could not receive focus");
            ui.Window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            ui.Window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            ui.Pump();
        }

        void OpenCard()
        {
            ui.Click("Prepare delivery");
            ui.Wait(() => host.Dialog is not null && ui.Has("Delivery method"), "The order dialog did not open");
            ui.Click("Delivery method");
            ui.Wait(() => host.BottomSheet is not null && ui.Has("Recipient card"), "The delivery sheet did not open");
            ui.Click("Recipient card");
            ui.Wait(() => host.HasModal && host.Dialog is null && host.BottomSheet is null && ui.Has("Edit name"),
                "Expected a popup anchored to the order");
        }

        void Expect(string value) =>
            ui.Wait(() => ui.All<TextBlock>().Any(label => label.Text == value), $"Expected {value}");
    }
}
