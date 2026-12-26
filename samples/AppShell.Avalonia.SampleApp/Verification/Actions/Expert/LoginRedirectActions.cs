namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

internal static class LoginRedirectActions
{
    internal static void Verify(DemoProbe ui)
    {
        ui.Click("Open order #42");
        ui.Wait(() => ui.Has("Sign in locally") && ui.Has("/orders/42?tab=delivery"),
            "The intercepted URI is missing from the sign-in page.");
        ui.Expect(!ui.Has("Parcel in transit"), "Order details appeared before sign-in.");
        ui.Click("Decline");
        ui.Wait(() => ui.Has("Rejected") && ui.Has("Open order #84"),
            "Declining did not reject the pending link.");
        ui.Expect(!ui.Has("Parcel in transit"), "Declining opened a protected page.");

        ui.Click("Open order #84");
        ui.Wait(() => ui.Has("Sign in locally") && ui.Has("/orders/84?tab=payments"),
            "The second link did not request sign-in.");
        ui.Click("Sign in locally");
        ui.Wait(() => ui.Has("Order #84") && ui.Has("Payment received") && ui.Has("Opened"),
            "Sign-in did not resume the payment tab of the second order.");
        ui.Expect(!ui.Has("Parcel in transit"), "The rejected link was replayed.");

        ui.Click("Back to links");
        ui.Wait(() => ui.Has("Open order #42"), "Back returned to sign-in.");
        ui.Click("Open order #42");
        ui.Wait(() => ui.Has("Parcel in transit") && ui.Has("Order #42"),
            "The signed-in session did not open the delivery tab.");
        ui.Expect(!ui.Has("Sign in locally"), "An active session requested another sign-in.");

        ui.Click("Sign out");
        ui.Wait(() => ui.Has("Open order #84") && ui.Has("Guest"), "Sign-out did not clear the session.");
        ui.Click("Open order #84");
        ui.Wait(() => ui.Has("Sign in locally"), "Sign-out left the protected route open.");
        ui.Click("Decline");
        ui.Wait(() => ui.Has("Rejected") && ui.Has("Open order #42"), "Declining after sign-out failed.");
    }
}
