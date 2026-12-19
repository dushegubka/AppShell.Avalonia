namespace AppShell.Avalonia.Controls.Transitions;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Media;
using global::Avalonia.Styling;

internal struct MotionFrame
{
    internal double? X { get; set; }
    internal double? Y { get; set; }
    internal double? Opacity { get; set; }

    internal readonly bool SameChannels(MotionFrame other) =>
        X.HasValue == other.X.HasValue && Y.HasValue == other.Y.HasValue &&
        Opacity.HasValue == other.Opacity.HasValue;

    internal static bool TryRead(KeyFrame frame, out MotionFrame values)
    {
        values = default;
        if (frame.KeySpline is not null || frame.Setters.Count == 0)
        {
            return false;
        }

        foreach (var item in frame.Setters)
        {
            if (item is not Setter { Property: { } property, Value: double value } || !double.IsFinite(value))
            {
                return false;
            }

            if (property == TranslateTransform.XProperty && values.X is null)
            {
                values.X = value;
            }
            else if (property == TranslateTransform.YProperty && values.Y is null)
            {
                values.Y = value;
            }
            else if (property == Visual.OpacityProperty && values.Opacity is null && value is >= 0 and <= 1)
            {
                values.Opacity = value;
            }
            else
            {
                return false;
            }
        }

        return true;
    }

    internal readonly Vector3D RelativeTo(TranslateTransform? origin) =>
        new(X is { } x ? x - (origin?.X ?? 0) : 0, Y is { } y ? y - (origin?.Y ?? 0) : 0, 0);

    internal readonly void Apply(Visual surface, ITransform? originalTransform)
    {
        if (Opacity is { } opacity)
        {
            surface.Opacity = opacity;
        }

        if (originalTransform is not TranslateTransform position ||
            !ReferenceEquals(surface.RenderTransform, position))
        {
            return;
        }

        if (X is { } x)
        {
            position.X = x;
        }

        if (Y is { } y)
        {
            position.Y = y;
        }
    }

    internal readonly MotionFrame Interpolate(MotionFrame to, double progress) => new()
    {
        X = X + (to.X - X) * progress,
        Y = Y + (to.Y - Y) * progress,
        Opacity = Opacity + (to.Opacity - Opacity) * progress
    };
}
