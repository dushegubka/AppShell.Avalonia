namespace AppShell.Avalonia.SampleApp.Verification;

using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.SampleApp.Views;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.VisualTree;

internal static partial class SampleVerification
{
    private const string GuardedAddress = "42 Station Road";
    private const string GuardedDeliveryError = "Delivery form dismissal did not preserve the unsaved address.";
    private const string DeliveryFocusError = "Focus did not return to the unsaved delivery address.";
    private const string DeliveryClosureError = "The delivery form stayed open after the user confirmed dismissal.";

    private static void VerifyGuardedDelivery(MainWindow window, bool bottomSheet)
    {
        var host = window.OverlayHost;
        var buttonName = bottomSheet ? "DeliverySheetButton" : "DeliveryDialogButton";
        window.UpdateLayout();
        var opener = window.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == buttonName && button.IsEffectivelyVisible);
        Activate(opener);
        WaitUntil(() => CurrentForm() is not null, GuardedDeliveryError);
        var original = CurrentForm();
        var field = FindAddress();
        EnterName(field, GuardedAddress);

        RequestDismiss();
        WaitUntil(() => host.Dialog?.Content is ConfirmationPrompt, GuardedDeliveryError);
        ((ConfirmationPrompt)host.Dialog!.Content).CancelCommand.Execute(null);
        WaitUntil(() => ReferenceEquals(CurrentForm(), original), GuardedDeliveryError);
        Require(ReferenceEquals(field, FindAddress()) && field.Text == GuardedAddress, GuardedDeliveryError);
        WaitUntil(() => field.IsFocused, DeliveryFocusError);

        WaitUntil(() =>
        {
            if (host.Dialog?.Content is ConfirmationPrompt)
            {
                return true;
            }

            // The form is restored before the pending confirmation task finishes its continuation.
            RequestDismiss();
            return false;
        }, GuardedDeliveryError);
        ((ConfirmationPrompt)host.Dialog!.Content).ConfirmCommand.Execute(null);
        WaitUntil(() => !host.HasModal, DeliveryClosureError);

        OverlayPresentation? CurrentForm() => bottomSheet ? host.BottomSheet : host.Dialog;

        TextBox FindAddress()
        {
            window.UpdateLayout();
            return window.GetVisualDescendants().OfType<TextBox>()
                .Single(box => box.Name == "DeliveryAddressInput" && box.IsEffectivelyVisible);
        }

        void RequestDismiss()
        {
            if (bottomSheet)
            {
                var drawer = host.GetVisualDescendants().OfType<DrawerPage>().Single();
                drawer.IsOpen = false;
            }
            else
            {
                window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            }
        }
    }
}
