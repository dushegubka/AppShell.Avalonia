namespace AppShell.Avalonia.Tests.Controls.Transitions;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Media;
using global::Avalonia.Styling;

internal static class KeyFrameSamples
{
    internal static Animation Move(double x, double end) => new()
    {
        Duration = TimeSpan.FromMinutes(1),
        Easing = new SineEaseInOut(),
        Children = { Frame(0, x, 0), Frame(1, end, 1) }
    };

    internal static KeyFrame Frame(double cue, double x, double alpha) => new()
    {
        Cue = new Cue(cue),
        Setters = { new Setter(TranslateTransform.XProperty, x), new Setter(Visual.OpacityProperty, alpha) }
    };
}
