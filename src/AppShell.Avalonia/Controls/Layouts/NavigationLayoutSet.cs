namespace AppShell.Avalonia.Controls.Layouts;

using global::Avalonia.Collections;

/// <summary>Only a change of width range or configuration needs a scan. Declaration order breaks ties.</summary>
internal sealed class NavigationLayoutSet
{
    private double _from;
    private double _until;

    internal NavigationLayoutSet(AppShell owner)
    {
        Rules.CollectionChanged += (_, _) =>
        {
            _until = 0;
            owner.UpdatePlacement(rulesChanged: true);
        };
    }

    internal AvaloniaList<NavigationLayout> Rules { get; } = new()
    {
        Validate = static rule => ArgumentNullException.ThrowIfNull(rule)
    };

    internal NavigationLayout? Current { get; private set; }

    internal bool Select(double width)
    {
        if (width >= _from && width < _until)
        {
            return false;
        }

        NavigationLayout? next = null;
        _until = double.PositiveInfinity;
        foreach (var rule in Rules)
        {
            if (rule.MinWidth > width)
            {
                _until = Math.Min(_until, rule.MinWidth);
            }
            else if (next is null || rule.MinWidth >= next.MinWidth)
            {
                next = rule;
            }
        }

        _from = next?.MinWidth ?? Math.Min(0, width);
        if (ReferenceEquals(Current, next))
        {
            return false;
        }

        Current = next;
        return true;
    }
}
