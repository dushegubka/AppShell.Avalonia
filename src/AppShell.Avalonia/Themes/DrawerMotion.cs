namespace AppShell.Avalonia.Themes;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls;

/// <summary>Seeds the presenter's first frame before the animation clock ticks.</summary>
internal static class DrawerMotion
{
    internal static Task StartAsync(KeyFrameTransition frames, Visual surface, bool opening, bool reversing,
        CancellationToken token)
    {
        if ((opening ? frames.Enter : frames.Exit) is not { } animation)
        {
            return Task.CompletedTask;
        }

        KeyFrameTransition.Validate(animation);
        var first = PrepareFirstFrame(animation, surface, reversing);
        // Avalonia writes the final fill as a local value. A drawer reuses the same surface on the next open.
        if (first is not null || animation.FillMode is FillMode.Forward or FillMode.Both)
        {
            animation = CopyForRun(animation, first);
        }

        return animation.RunAsync(surface, token);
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

    private static Animation CopyForRun(Animation animation, KeyFrame? first)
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
            FillMode = animation.FillMode is FillMode.Both or FillMode.Backward ? FillMode.Backward : FillMode.None,
            SpeedRatio = animation.SpeedRatio
        };
        for (var index = 0; index < animation.Children.Count; index++)
        {
            resumed.Children.Add(index == 0 && first is not null ? first : animation.Children[index]);
        }

        return resumed;
    }
}
