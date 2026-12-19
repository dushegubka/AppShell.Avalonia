namespace AppShell.Avalonia.SampleApp.Views.Transitions;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Media;
using global::Avalonia.Styling;

/// <summary>Bounce into place from the measured top edge, then lift and fade on dismissal.</summary>
public sealed class SearchTransition : IPageTransition
{
    private static readonly QuadraticEaseOut _enter = new();
    private static readonly CubicEaseIn _exit = new();

    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        if ((to ?? from) is not { } surface || cancellationToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        // Reversing an in-flight transition preserves the last displayed position.
        var position = surface.RenderTransform as TranslateTransform ??
                       new TranslateTransform(0, forward ? -surface.Bounds.Height : 0);
        surface.RenderTransform = position;
        var end = forward ? 0 : Math.Max(-surface.Bounds.Height, position.Y - 24d);
        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(forward ? 310 : 140),
            Easing = forward ? _enter : _exit,
            FillMode = FillMode.Forward,
            Children = { Frame(0, position.Y, surface.Opacity) }
        };
        if (forward)
        {
            // Keep the overshoot inside the margin even on the compact search card.
            animation.Children.Add(Frame(0.82, Math.Min(4, Math.Abs(position.Y) * 0.06), 1));
        }

        animation.Children.Add(Frame(1, end, forward ? 1 : 0));
        return animation.RunAsync(surface, cancellationToken);
    }

    private static KeyFrame Frame(double cue, double offset, double opacity) => new()
    {
        Cue = new Cue(cue),
        Setters =
        {
            new Setter(TranslateTransform.YProperty, offset),
            new Setter(Visual.OpacityProperty, opacity)
        }
    };
}
