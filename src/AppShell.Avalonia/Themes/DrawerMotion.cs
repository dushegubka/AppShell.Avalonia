namespace AppShell.Avalonia.Themes;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Transitions;

/// <summary>Seeds the presenter's first frame before the animation clock ticks.</summary>
internal static class DrawerMotion
{
    internal static TimeSpan Duration(Control target, string? legacyKey = null)
    {
        if (target.FindResource("AppShell.Motion.Enabled") is false)
        {
            return TimeSpan.Zero;
        }

        if (target.FindResource("AppShell.Motion.Duration") is TimeSpan duration)
        {
            return duration;
        }

        return legacyKey is not null && target.FindResource(legacyKey) is TimeSpan legacy
            ? legacy
            : TimeSpan.FromMilliseconds(180);
    }

    internal static Task StartAsync(KeyFrameTransition frames, Visual surface, bool opening, bool reversing,
        CancellationToken token)
    {
        if ((opening ? frames.Enter : frames.Exit) is not { } animation)
        {
            return Task.CompletedTask;
        }

        KeyFrameTransition.Validate(animation);
        var first = PrepareFirstFrame(animation, surface, reversing);
        var fill = ResolveFill(animation);
        if (first is not null || animation.FillMode != fill)
        {
            animation = CopyForRun(animation, first, fill);
        }

        return CompositionTransition.PlayAsync(surface, animation, token, isolated: true);
    }

    private static KeyFrame? PrepareFirstFrame(Animation animation, Visual surface, bool reversing)
    {
        if (animation.Children.Count == 0 || animation.Children[0] is not { Cue.CueValue: 0 } first ||
            first.KeyTime != TimeSpan.Zero || animation.PlaybackDirection != PlaybackDirection.Normal)
        {
            return null;
        }

        // A shared XAML animation can be in use in another window.
        var replacement = reversing ? new KeyFrame { Cue = new Cue(0), KeySpline = first.KeySpline } : null;
        foreach (var item in first.Setters)
        {
            if (item is Setter { Property: { } property, Value: double value } &&
                (property == Visual.OpacityProperty || property == TranslateTransform.XProperty ||
                 property == TranslateTransform.YProperty))
            {
                AvaloniaObject target = surface;
                if (property != Visual.OpacityProperty)
                {
                    if (surface.RenderTransform is not TranslateTransform position)
                    {
                        position = new TranslateTransform();
                        surface.RenderTransform = position;
                    }

                    target = position;
                }

                if (replacement is null)
                {
                    target.SetValue(property, value);
                }
                else
                {
                    replacement.Setters.Add(new Setter(property, target.GetValue(property)));
                }
            }
            else
            {
                replacement?.Setters.Add(item);
            }
        }

        return replacement;
    }

    private static FillMode ResolveFill(Animation animation)
    {
        // Keep the last frame until the host hides the surface. Restrict final fill to the properties
        // the host restores, otherwise a layout setter such as Height=0 survives the next opening.
        var backwards = animation.FillMode is FillMode.Backward or FillMode.Both;
        foreach (var frame in animation.Children)
        {
            foreach (var item in frame.Setters)
            {
                if (item is not Setter { Property: { } property } ||
                    (property != Visual.OpacityProperty && property != TranslateTransform.XProperty &&
                     property != TranslateTransform.YProperty))
                {
                    return backwards ? FillMode.Backward : FillMode.None;
                }
            }
        }

        return backwards ? FillMode.Both : FillMode.Forward;
    }

    private static Animation CopyForRun(Animation animation, KeyFrame? first, FillMode fill)
    {
        var resumed = new Animation
        {
            Duration = animation.Duration,
            Easing = animation.Easing,
            Delay = animation.Delay,
            DelayBetweenIterations = animation.DelayBetweenIterations,
            IterationCount = animation.IterationCount,
            PlaybackBehavior = animation.PlaybackBehavior,
            PlaybackDirection = animation.PlaybackDirection,
            FillMode = fill,
            SpeedRatio = animation.SpeedRatio
        };
        for (var index = 0; index < animation.Children.Count; index++)
        {
            resumed.Children.Add(index == 0 && first is not null ? first : animation.Children[index]);
        }

        return resumed;
    }
}
