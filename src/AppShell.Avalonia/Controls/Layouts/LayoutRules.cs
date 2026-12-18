namespace AppShell.Avalonia.Controls.Layouts;

using global::Avalonia.Collections;

/// <summary>Cache the active interval. Only boundary crossings and list mutations require a scan.</summary>
internal sealed class LayoutRules<T> where T : class
{
    private readonly Func<T, double> _minimum;
    private double _from;
    private double _until;

    internal LayoutRules(Func<T, double> minimum, Action changed)
    {
        _minimum = minimum;
        Rules.CollectionChanged += (_, _) =>
        {
            _until = double.NegativeInfinity;
            changed();
        };
    }

    internal AvaloniaList<T> Rules { get; } = new()
    {
        Validate = static rule => ArgumentNullException.ThrowIfNull(rule)
    };

    internal T? Current { get; private set; }

    internal bool Select(double width)
    {
        if (width >= _from && width < _until)
        {
            return false;
        }

        T? next = null;
        _until = double.PositiveInfinity;
        _from = Math.Min(0, width);
        foreach (var rule in Rules)
        {
            var min = _minimum(rule);
            if (min > width)
            {
                _until = Math.Min(_until, min);
            }
            else if (min >= _from)
            {
                _from = min;
                next = rule;
            }
        }

        if (ReferenceEquals(Current, next))
        {
            return false;
        }

        Current = next;
        return true;
    }
}
