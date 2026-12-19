namespace AppShell.Avalonia.Controls.Transitions;

using global::Avalonia.Animation.Easings;

/// <summary>Shares the last eased fraction with a reversal without touching controls on the render thread.</summary>
internal sealed class RenderProgress : Easing
{
    private readonly Easing _easing;
    private double _value = double.NaN;

    internal RenderProgress(Easing easing)
    {
        _easing = easing;
    }

    internal double? Value
    {
        get
        {
            var value = Volatile.Read(ref _value);
            return double.IsNaN(value) ? null : value;
        }
    }

    public override double Ease(double progress)
    {
        var value = _easing.Ease(progress);
        Volatile.Write(ref _value, value);
        return value;
    }
}
