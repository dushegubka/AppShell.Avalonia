namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class WorkspaceVerification
{
    private const string Missing = "The sample needs an independent status menu and an adaptive inspector.";
    private const string StateError = "Changing the inspector size or the local menu must preserve the open document.";

    private const string ResizeError = "The side resize target must stay usable without an idle grip.";
    private const string ClippedAction = "The inspector Back button must fit the open drawer without scrolling.";

    internal static void Run(MainWindow window)
    {
        var shell = window.ShellControl;
        var section = shell.SelectedSection!;
        var page = section.CurrentPage;
        var menu = shell.GetVisualDescendants().OfType<ShellNavigationView>().SingleOrDefault();
        var inspector = shell.Drawers.SingleOrDefault(p => p.Name == "InspectorDrawer");
        if (menu is null || inspector is null || shell.Header is null || shell.Footer is null)
        {
            throw new InvalidOperationException(Missing);
        }

        window.ShowNavigationEvents();
        SampleVerification.Require(menu.ContainerFromIndex(0) is TabItem first && first.Focus(NavigationMethod.Tab),
            StateError);
        window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        Dispatcher.UIThread.RunJobs();
        var openInspector = DrawerVerification.FindToggle(window, DrawerPlacement.Right);
        OverlaysVerification.Activate(openInspector);
        var moveBelow = inspector.GetVisualDescendants().OfType<CheckBox>().Single();
        OverlaysVerification.Activate(moveBelow);
        var originalHeight = window.Height;
        window.Width = 420;
        window.UpdateLayout();
        var notes = DrawerVerification.FindToggle(window, DrawerPlacement.Bottom);
        OverlaysVerification.Activate(notes);
        SampleVerification.Require(inspector.IsOpen && inspector.DrawerPlacement == DrawerPlacement.Right, StateError);
        OverlaysVerification.Activate(notes);
        SampleVerification.Require(inspector.IsOpen && inspector.DrawerPlacement == DrawerPlacement.Bottom &&
                                   AutomationProperties.GetName(openInspector)
                                       ?.Contains("Bottom", StringComparison.OrdinalIgnoreCase) == true &&
                                   openInspector.GetVisualDescendants().OfType<TextBlock>()
                                       .Any(text => text.IsEffectivelyVisible && text.Text == "Auto"), StateError);
        window.Height = 360;
        window.Width = 320;
        window.UpdateLayout();
        var left = DrawerVerification.FindToggle(window, DrawerPlacement.Left);
        OverlaysVerification.Activate(left);
        SampleVerification.Require(inspector.IsOpen && inspector.DrawerPlacement == DrawerPlacement.Right, StateError);
        OverlaysVerification.Activate(left);
        SampleVerification.Require(inspector.IsOpen && inspector.DrawerPlacement == DrawerPlacement.Bottom, StateError);
        foreach (var (width, edge, mode) in new[]
                 {
                     (320, DrawerPlacement.Bottom, SplitViewDisplayMode.Overlay),
                     (420, DrawerPlacement.Bottom, SplitViewDisplayMode.Overlay),
                     (840, DrawerPlacement.Right, SplitViewDisplayMode.Overlay),
                     (1240, DrawerPlacement.Right, SplitViewDisplayMode.Inline)
                 })
        {
            window.Width = width;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            VerifyInspectorAction(inspector);
            SampleVerification.Require(inspector.Bounds.Height > 0 &&
                                       (edge != DrawerPlacement.Bottom ||
                                        inspector.DrawerLength <= inspector.Bounds.Height), ClippedAction);
            if (mode == SplitViewDisplayMode.Inline)
            {
                VerifyResize(window, inspector);
            }

            SampleVerification.Require(menu.SelectedIndex == 1 && inspector.IsOpen &&
                                       inspector.DrawerPlacement == edge && inspector.DisplayMode == mode &&
                                       ReferenceEquals(section, shell.SelectedSection) &&
                                       ReferenceEquals(page, section.CurrentPage), StateError);
        }

        window.Height = originalHeight;
        OverlaysVerification.Activate(moveBelow);
        OverlaysVerification.Activate(InspectorBack(inspector));
        SampleVerification.WaitUntil(() => !inspector.IsOpen, StateError);
        SampleVerification.Require(ReferenceEquals(page, section.CurrentPage), StateError);
        window.ShowNavigationEvents(false);
        menu.SelectedIndex = 0;
    }

    private static void VerifyResize(MainWindow window, DrawerPage inspector)
    {
        var resize = inspector.GetVisualDescendants().OfType<Thumb>()
            .Single(thumb => thumb.Name == "PART_DrawerResize" && thumb.IsEffectivelyVisible);
        SampleVerification.Require(resize.Bounds.Width > 0 && resize.Focusable &&
                                   resize.IsHitTestVisible && resize.Opacity == 0, ResizeError);
        var middle = resize.TranslatePoint(new Point(resize.Bounds.Width / 2, resize.Bounds.Height / 2), window);
        window.MouseMove(middle!.Value);
        Dispatcher.UIThread.RunJobs();
        SampleVerification.Require(resize.IsPointerOver && resize.Opacity > 0, ResizeError);
        window.MouseMove(default);
        var length = inspector.DrawerLength;
        SampleVerification.Require(resize.Focus(NavigationMethod.Tab), ResizeError);
        window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
        Dispatcher.UIThread.RunJobs();
        SampleVerification.Require(resize.Opacity > 0 && inspector.DrawerLength > length, ResizeError);
    }

    private static Button InspectorBack(DrawerPage inspector) =>
        inspector.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Back") &&
                                                                           button.GetVisualAncestors()
                                                                               .OfType<DrawerPage>().First() ==
                                                                           inspector);

    private static void VerifyInspectorAction(DrawerPage inspector)
    {
        var back = InspectorBack(inspector);
        var origin = back.TranslatePoint(default, inspector);
        if (back.FindAncestorOfType<ScrollViewer>() is { } viewport)
        {
            var position = back.TranslatePoint(default, viewport);
            SampleVerification.Require(position is { } offset && offset.Y >= 0 &&
                                       offset.Y + back.Bounds.Height <= viewport.Bounds.Height, ClippedAction);
        }

        var bottom = inspector.DrawerPlacement == DrawerPlacement.Bottom;
        var topEdge = bottom ? Math.Max(0, inspector.Bounds.Height - inspector.DrawerLength) : 0;
        SampleVerification.Require(back.IsEffectivelyVisible && back.Bounds.Height > 0 &&
                                   origin is { } point && point.Y >= topEdge &&
                                   point.Y + back.Bounds.Height <= inspector.Bounds.Height, ClippedAction);
    }
}
