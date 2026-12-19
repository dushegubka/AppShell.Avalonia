namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using Transitions;

/// <summary>Slides the drawer by its actual width or height, starting at its current position on reversal.</summary>
public sealed class DrawerSlide : IPageTransition
{
    private static readonly SineEaseInOut _defaultEasing = new();

    /// <summary>Time for the full travel. Zero disables the slide.</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(240);

    /// <summary>Timing curve for each direction.</summary>
    public Easing Easing { get; set; } = _defaultEasing;

    /// <inheritdoc />
    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        if ((to ?? from) is not { TemplatedParent: SplitView split } surface ||
            Duration <= TimeSpan.Zero || cancellationToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        var edge = split.PanePlacement;
        var vertical = edge is SplitViewPanePlacement.Top or SplitViewPanePlacement.Bottom;
        var length = vertical ? surface.Bounds.Height : surface.Bounds.Width;
        var hidden = edge is SplitViewPanePlacement.Left or SplitViewPanePlacement.Top ? -length : length;
        var property = vertical ? TranslateTransform.YProperty : TranslateTransform.XProperty;
        var position = surface.RenderTransform as TranslateTransform;
        var start = position?.GetValue(property) ?? (forward ? hidden : 0);
        var end = forward ? 0 : hidden;
        var fadeIn = forward && surface.Opacity < 1;
        if (length <= 0 || (start.Equals(end) && !fadeIn))
        {
            return Task.CompletedTask;
        }

        // Seed the first frame synchronously. A short reversal only travels the remaining distance.
        position ??= new TranslateTransform();
        position.SetValue(property, start);
        if (surface.RenderTransform is null)
        {
            surface.RenderTransform = position;
        }

        var distance = Math.Abs(end - start) / length;
        var remaining = fadeIn ? Math.Max(distance, 1 - surface.Opacity) : distance;
        // For an eased slide, acceleration scales with distance / duration². Linear shortening
        // would make a short reversal finish in a single frame with a sharp acceleration spike.
        var fraction = Math.Min(1, remaining);
        var ticks = (long)(Duration.Ticks * (Easing is SineEaseInOut ? Math.Sqrt(fraction) : fraction));
        var duration = TimeSpan.FromTicks(Math.Max(1, ticks));
        var fromFrame = vertical ? new MotionFrame { Y = start } : new MotionFrame { X = start };
        var toFrame = vertical ? new MotionFrame { Y = end } : new MotionFrame { X = end };
        if (fadeIn)
        {
            fromFrame.Opacity = surface.Opacity;
            toFrame.Opacity = 1;
        }

        if (CompositionTransition.TrySlide(surface, fromFrame, toFrame, duration, Easing, cancellationToken)
            is { } task)
        {
            return task;
        }

        var slide = new Animation
        {
            Duration = duration,
            Easing = Easing,
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(property, start) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(property, end) } }
            }
        };
        if (fadeIn)
        {
            // The outgoing effect may have been a fade from another adaptive layout.
            slide.Children[0].Setters.Add(new Setter(Visual.OpacityProperty, surface.Opacity));
            slide.Children[1].Setters.Add(new Setter(Visual.OpacityProperty, 1d));
        }

        return slide.RunAsync(surface, cancellationToken);
    }
}
