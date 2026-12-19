namespace AppShell.Avalonia.Themes;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Media;

internal static class DrawerMotion
{
    private const string DurationKey = "AppShell.TopDrawerSlideDuration";
    private static readonly CubicEaseOut _ease = new();

    private static readonly AttachedProperty<IDisposable?> _translationProperty =
        AvaloniaProperty.RegisterAttached<Panel, IDisposable?>("SlideTranslation", typeof(DrawerMotion));

    public static readonly AttachedProperty<bool> SlideInProperty =
        AvaloniaProperty.RegisterAttached<Panel, bool>("SlideIn", typeof(DrawerMotion));

    static DrawerMotion()
    {
        SlideInProperty.Changed.AddClassHandler<Panel>(static (pane, _) => Update(pane));
    }

    public static bool GetSlideIn(Panel pane) => pane.GetValue(SlideInProperty);
    public static void SetSlideIn(Panel pane, bool value) => pane.SetValue(SlideInProperty, value);

    private static void Update(Panel pane)
    {
        if (!GetSlideIn(pane))
        {
            pane.GetValue(_translationProperty)?.Dispose();
            pane.ClearValue(_translationProperty);
            return;
        }

        // A style may own the transform even while its binding currently returns null.
        if (pane.IsSet(Visual.RenderTransformProperty) || pane.TemplatedParent is not SplitView split ||
            pane.FindResource(DurationKey) is not TimeSpan duration || duration <= TimeSpan.Zero)
        {
            return;
        }

        // Moving the whole surface would also move the strip that is already visible in compact mode.
        if (split.DisplayMode is SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay ||
            split.OpenPaneLength <= 0)
        {
            return;
        }

        // Seed the offset before the first tick. Resizing an open pane must not restart its entrance.
        var translation = new TranslateTransform(0, -split.OpenPaneLength)
        {
            Transitions =
            [
                new DoubleTransition
                {
                    Property = TranslateTransform.YProperty,
                    Duration = duration,
                    Easing = _ease
                }
            ]
        };
        var lease = pane.SetValue(Visual.RenderTransformProperty, translation, BindingPriority.Style);
        pane.SetValue(_translationProperty, lease);
        translation.Y = 0;
    }
}
