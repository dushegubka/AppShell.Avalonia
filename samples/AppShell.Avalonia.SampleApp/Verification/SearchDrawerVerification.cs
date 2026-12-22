namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.Views;
using global::AppShell.Avalonia.SampleApp.Views.Transitions;

internal static class SearchDrawerVerification
{
    private const string TransitionError = "The search motion picker must select three distinct drawer transitions.";

    private const string AbruptStep =
        "The sampled search easing advanced by more than a quarter of its range in 33 ms.";

    private const string ModalScrim = "AppShell.Overlay.ScrimBrush";
    private const string OverlayError = "Opening search must shade the entire shell without moving or resizing it.";
    private const string PushError = "Only the explicit push option should reserve space and remove the scrim.";

    private const string DismissError =
        "Tapping the shaded shell must dismiss only search and leave the other panels open.";

    private const string ScopeError =
        "Selecting the backdrop scope must update the shell without replacing the search field.";

    private const string FocusError = "Keyboard navigation must start in the search field and stay inside the overlay.";
    private const string QueryError = "Changing the presentation must preserve the open search and its query.";
    private const string ClippedSearch = "Search controls must fit inside the rounded search surface.";

    internal static void Open(MainWindow window, ToggleButton toggle, DrawerPage search)
    {
        var shell = window.ShellControl;
        var section = shell.SelectedSection!;
        var left = shell.Drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Left);
        var right = shell.Drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Right);
        var pageBounds = BoundsInWindow(section, window);
        var leftBounds = BoundsInWindow(left, window);
        var rightBounds = BoundsInWindow(right, window);
        var scrim = window.FindResource(ModalScrim) as IBrush;

        VerifyTransitions(window, toggle, search);
        Activate(window, toggle);
        SampleVerification.Require(scrim is not null && search.IsOpen &&
                                   search.DisplayMode == SplitViewDisplayMode.Overlay &&
                                   ReferenceEquals(search.BackdropBrush, scrim) &&
                                   BoundsInWindow(section, window) == pageBounds &&
                                   BoundsInWindow(left, window) == leftBounds &&
                                   BoundsInWindow(right, window) == rightBounds, OverlayError);

        var query = search.GetVisualDescendants().OfType<TextBox>().Single(item => item.Name == "SearchInput");
        query.SetCurrentValue(TextBox.TextProperty, "inv");
        var push = search.GetVisualDescendants().OfType<CheckBox>().Single();
        var rightButton = DrawerVerification.FindToggle(window, DrawerPlacement.Right);
        var area = search.GetVisualDescendants().OfType<ComboBox>().Single();
        var surface = search.GetVisualDescendants().OfType<Border>().Single(item => item.Name == "SearchBox");
        var inner = BoundsInWindow(surface, window).Deflate(surface.Padding).Deflate(surface.BorderThickness);
        SampleVerification.Require(inner.Contains(BoundsInWindow(query, window)) &&
                                   inner.Contains(BoundsInWindow(push, window)) &&
                                   inner.Contains(BoundsInWindow(area, window)), ClippedSearch);
        VerifyKeyboard(window, query, push, area);
        VerifyScopes(window, search, area, rightButton);
        Activate(window, push);
        var inset = new Thickness(0, search.DrawerLength, 0, 0);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var hit = window.InputHitTest(BoundsInWindow(rightButton, window).Center) as Visual;
        SampleVerification.Require(search.IsOpen && !area.IsEffectivelyEnabled &&
                                   search.DisplayMode == SplitViewDisplayMode.Inline &&
                                   search.BackdropBrush is null && hit is not null &&
                                   (ReferenceEquals(hit, rightButton) || rightButton.IsVisualAncestorOf(hit)) &&
                                   BoundsInWindow(section, window) == pageBounds.Deflate(inset) &&
                                   BoundsInWindow(left, window) == leftBounds.Deflate(inset) &&
                                   BoundsInWindow(right, window) == rightBounds.Deflate(inset), PushError);

        Activate(window, push);
        SampleVerification.Require(search.IsOpen && ReferenceEquals(search.BackdropBrush, scrim) &&
                                   BoundsInWindow(section, window) == pageBounds &&
                                   BoundsInWindow(left, window) == leftBounds &&
                                   BoundsInWindow(right, window) == rightBounds, OverlayError);
        SampleVerification.Require(query.IsAttachedToVisualTree() && query.Text == "inv" &&
                                   search.GetVisualDescendants().OfType<TextBlock>()
                                       .Any(text => text.Text == "Invoice"),
            QueryError);

        VerifyDismissal(window, toggle, BoundsInWindow(rightButton, window).Center);
        VerifyDismissal(window, toggle, BoundsInWindow((Control)shell.Footer!, window).Center);
        VerifyDismissal(window, toggle, BoundsInWindow(search, window).TopLeft + new Vector(2, 8));
        VerifyDismissal(window, toggle, BoundsInWindow(search, window).BottomLeft + new Vector(34, -15));
        SampleVerification.Require(search.IsOpen && query.Text == "inv", QueryError);
    }

    private static void VerifyTransitions(MainWindow window, ToggleButton toggle, DrawerPage search)
    {
        var header = (Control)window.ShellControl.Header!;
        var picker = header.GetVisualDescendants().OfType<ComboBox>().SingleOrDefault(c => c.Name == "SearchMotion");
        SampleVerification.Require(picker is { IsEffectivelyVisible: true, ItemCount: 3 } &&
                                   picker.Bounds.Width > 0 && picker.Bounds.Height > 0, TransitionError);

        for (var index = 0; index < 3; index++)
        {
            picker!.SelectedIndex = index;
            Activate(window, toggle);
            var expected = index switch
            {
                0 => Drawer.GetTransition(search) is DrawerSlide,
                1 => Drawer.GetTransition(search) is KeyFrameTransition { Enter: not null, Exit: not null },
                _ => Drawer.GetTransition(search) is SearchTransition
            };
            SampleVerification.Require(expected && search.IsOpen, TransitionError);
            if (Drawer.GetTransition(search) is KeyFrameTransition { Enter: { } enter, Exit: { } exit })
            {
                VerifyPacing(enter);
                VerifyPacing(exit);
            }

            Activate(window, toggle);
            SampleVerification.Require(!search.IsOpen, TransitionError);
        }

        picker!.SelectedIndex = 0;
    }

    private static void VerifyPacing(Animation motion)
    {
        // Check the two-keyframe sample at different offsets, independently of wall-clock speed.
        var step = motion.SpeedRatio / (30 * motion.Duration.TotalSeconds);
        SampleVerification.Require(motion.Children.Count == 2 && step is > 0 and < 1, AbruptStep);
        for (var t = 0d; t < 1; t += 0.01)
        {
            var change = motion.Easing.Ease(Math.Min(1, t + step)) - motion.Easing.Ease(t);
            SampleVerification.Require(change is >= 0 and <= 0.25, AbruptStep);
        }
    }

    private static void VerifyScopes(MainWindow window, DrawerPage search, ComboBox area, ToggleButton right)
    {
        var headerPoint = BoundsInWindow(right, window).Center;
        var footerPoint = BoundsInWindow((Control)window.ShellControl.Footer!, window).Center;
        foreach (var index in new[] { 1, 2, 0 })
        {
            area.SelectedIndex = index;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
            var expected = index == 0 || (index == 2 && window.ShellControl.Bounds.Width < 720)
                ? DrawerBackdropScope.Shell
                : DrawerBackdropScope.Content;
            var shadeFrame = expected == DrawerBackdropScope.Shell;
            SampleVerification.Require(search.IsOpen && Drawer.GetBackdropScope(search) == expected &&
                                       IsShaded(headerPoint) == shadeFrame && IsShaded(footerPoint) == shadeFrame &&
                                       IsShaded(BoundsInWindow(search, window).BottomLeft + new Vector(34, -15)),
                ScopeError);
        }

        bool IsShaded(Point point) => window.InputHitTest(point) is Border target &&
                                      ReferenceEquals(target.Background, search.BackdropBrush);
    }

    private static void VerifyKeyboard(MainWindow window, TextBox query, CheckBox push, ComboBox area)
    {
        SampleVerification.Require(query.IsFocused, FocusError);
        window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        Dispatcher.UIThread.RunJobs();
        SampleVerification.Require(push.IsFocused, FocusError);
        window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        Dispatcher.UIThread.RunJobs();
        SampleVerification.Require(area.IsFocused, FocusError);
        window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        Dispatcher.UIThread.RunJobs();
        SampleVerification.Require(query.IsFocused, FocusError);
    }

    private static void VerifyDismissal(MainWindow window, ToggleButton toggle, Point point)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var scrim = window.FindResource(ModalScrim);
        SampleVerification.Require(
            window.InputHitTest(point) is Border target && ReferenceEquals(target.Background, scrim),
            OverlayError);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        SampleVerification.Require(toggle.IsChecked == false &&
                                   window.ShellControl.Drawers.All(d =>
                                       d.IsOpen == (d.DrawerPlacement != DrawerPlacement.Top)),
            DismissError);
        Activate(window, toggle);
    }

    private static Rect BoundsInWindow(Control control, MainWindow window) =>
        new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

    private static void Activate(MainWindow window, Button button)
    {
        OverlaysVerification.Activate(button);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}
