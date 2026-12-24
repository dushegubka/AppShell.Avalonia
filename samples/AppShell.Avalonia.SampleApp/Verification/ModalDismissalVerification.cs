namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class ModalDismissalVerification
{
    private const string GuardedAddress = "42 Station Road";

    private const string GuardedDeliveryError = "Delivery form dismissal did not preserve the unsaved address.";

    private const string DeliveryFocusError = "Focus did not return to the unsaved delivery address.";

    private const string DeliveryClosureError = "The delivery form stayed open after the user confirmed dismissal.";

    private const string DeliveryShortcutError = "Ctrl+W did not close the active unmodified delivery dialog.";

    private const string GeneratedOverlayError = "The generated delivery overlay did not deliver the expected address.";

    internal static void VerifyGeneratedPopupAndToast(MainWindow window)
    {
        var popup = window.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == "DeliveryPopupButton" && button.IsEffectivelyVisible);
        OverlaysVerification.Activate(popup);

        DeliveryAddressView? popupView = null;
        SampleVerification.WaitUntil(() =>
        {
            window.UpdateLayout();
            popupView = window.GetVisualDescendants().OfType<DeliveryAddressView>()
                .FirstOrDefault(view => view.IsEffectivelyVisible &&
                                        view.GetVisualAncestors().Any(ancestor => ancestor is FlyoutPresenter));
            return popupView is not null;
        }, GeneratedOverlayError);
        ((DeliveryAddressViewModel)popupView!.DataContext!).Save();
        SampleVerification.WaitUntil(() => !popupView.IsEffectivelyVisible || !popupView.IsAttachedToVisualTree(),
            GeneratedOverlayError);

        var toast = window.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == "DeliveryToastButton" && button.IsEffectivelyVisible);
        OverlaysVerification.Activate(toast);
        SampleVerification.WaitUntil(() => window.OverlayHost.Toasts.Any(item => item.Content is DeliveryAddressView),
            GeneratedOverlayError);
        var view = (DeliveryAddressView)window.OverlayHost.Toasts.Single(item => item.Content is DeliveryAddressView)
            .Content;
        ((DeliveryAddressViewModel)view.DataContext!).Save();
        SampleVerification.WaitUntil(() => !window.OverlayHost.Toasts.Any(item => ReferenceEquals(item.Content, view)),
            GeneratedOverlayError);
    }

    private const string AdaptiveAddress = "85 Hill Avenue";

    private const string AdaptiveDeliverySheetError = "Adaptive delivery did not switch to a BottomSheet.";

    private const string AdaptiveDeliveryOwnerError = "The BottomSheet does not own the original delivery form.";

    private const string AdaptiveDeliveryAttachmentError = "The delivery field did not attach to the BottomSheet.";

    private const string AdaptiveDeliveryDetachmentError =
        "The delivery form stayed attached after saving the BottomSheet.";

    private const string AdaptiveDeliveryError =
        "Adaptive delivery must preserve the same form and input across a resize.";

    private const string AdaptiveDeliveryPopupError =
        "Adaptive delivery did not open a popup at the default window size.";

    private const string AdaptiveDeliveryResultError =
        "The original adaptive delivery request did not return the saved address.";

    internal static void VerifyAdaptiveDelivery(MainWindow window)
    {
        var originalWidth = window.Width;
        try
        {
            window.UpdateLayout();
            var opener = window.GetVisualDescendants().OfType<Button>()
                .Single(button => button.Name == "AdaptiveDeliveryButton" && button.IsEffectivelyVisible);
            OverlaysVerification.Activate(opener);

            DeliveryAddressView? original = null;
            SampleVerification.WaitUntil(() =>
            {
                window.UpdateLayout();
                original = window.GetVisualDescendants().OfType<DeliveryAddressView>().FirstOrDefault(view =>
                    view.IsEffectivelyVisible &&
                    view.GetVisualAncestors().Any(ancestor => ancestor is FlyoutPresenter));
                return original is not null;
            }, AdaptiveDeliveryPopupError);
            var view = original!;
            var field = view.GetVisualDescendants().OfType<TextBox>().Single();
            OverlaysVerification.EnterName(field, AdaptiveAddress);

            window.Width = 560;
            SampleVerification.WaitUntil(() =>
            {
                window.UpdateLayout();
                return window.OverlayHost.BottomSheet is not null;
            }, AdaptiveDeliverySheetError);
            SampleVerification.Require(ReferenceEquals(window.OverlayHost.BottomSheet!.Content, view),
                AdaptiveDeliveryOwnerError);
            SampleVerification.WaitUntil(() => field.IsAttachedToVisualTree(), AdaptiveDeliveryAttachmentError);

            var viewModel = (DeliveryAddressViewModel)view.DataContext!;
            SampleVerification.Require(ReferenceEquals(view.GetVisualDescendants().OfType<TextBox>().Single(), field) &&
                                       field.Text == AdaptiveAddress && viewModel.Address == AdaptiveAddress,
                AdaptiveDeliveryError);
            // This verification drives layout without the desktop animation clock.
            var pane = view.GetVisualAncestors().OfType<Panel>()
                .Single(control => control.Name == "PART_PaneRoot" && control.TemplatedParent is SplitView);
            pane.Transitions = null;
            window.UpdateLayout();

            viewModel.Save();
            SampleVerification.WaitUntil(() =>
            {
                window.UpdateLayout();
                return !window.OverlayHost.HasModal && !view.IsAttachedToVisualTree();
            }, AdaptiveDeliveryDetachmentError);
            SampleVerification.WaitUntil(() => window.GetVisualDescendants().OfType<TextBlock>()
                    .Any(status => status.Name == "DeliveryAddressStatus" && status.Text == AdaptiveAddress),
                AdaptiveDeliveryResultError);
        }
        finally
        {
            window.Width = originalWidth;
            window.UpdateLayout();
        }
    }

    internal static void VerifyGuardedDelivery(MainWindow window, bool bottomSheet)
    {
        var host = window.OverlayHost;
        var buttonName = bottomSheet ? "DeliverySheetButton" : "DeliveryDialogButton";
        window.UpdateLayout();
        var opener = window.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == buttonName && button.IsEffectivelyVisible);
        OverlaysVerification.Activate(opener);
        SampleVerification.WaitUntil(() => CurrentForm() is not null, GuardedDeliveryError);
        if (!bottomSheet)
        {
            SampleVerification.WaitUntil(() => FindAddress().IsFocused, DeliveryFocusError);
            window.KeyPress(Key.W, RawInputModifiers.Control, PhysicalKey.W, null);
            SampleVerification.WaitUntil(() => !host.HasModal, DeliveryShortcutError);
            OverlaysVerification.Activate(opener);
            SampleVerification.WaitUntil(() => CurrentForm() is not null, GuardedDeliveryError);
        }

        var original = CurrentForm();
        var field = FindAddress();
        OverlaysVerification.EnterName(field, GuardedAddress);

        RequestDismiss();
        SampleVerification.WaitUntil(() => host.Dialog?.Content is ConfirmationPrompt, GuardedDeliveryError);
        ((ConfirmationPrompt)host.Dialog!.Content).CancelCommand.Execute(null);
        SampleVerification.WaitUntil(() => ReferenceEquals(CurrentForm(), original), GuardedDeliveryError);
        SampleVerification.Require(ReferenceEquals(field, FindAddress()) && field.Text == GuardedAddress,
            GuardedDeliveryError);
        SampleVerification.WaitUntil(() => field.IsFocused, DeliveryFocusError);

        SampleVerification.WaitUntil(() =>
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
        SampleVerification.WaitUntil(() => !host.HasModal, DeliveryClosureError);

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
                var drawer = host.GetVisualDescendants().OfType<DrawerPage>()
                    .Single(page => page.Name == AppShellOverlayHost.BottomSheetDrawerPart);
                drawer.IsOpen = false;
            }
            else
            {
                window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            }
        }
    }
}
