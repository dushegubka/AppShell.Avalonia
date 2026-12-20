namespace AppShell.Avalonia.Controls.Overflow;

using ControlList = global::Avalonia.Controls.Controls;

/// <summary>One horizontal layout pass. The overflow button takes the last slot when present.</summary>
internal readonly struct NavigationSlots
{
    internal int Visible { get; private init; }
    internal double? EqualWidth { get; private init; }
    internal double Gap { get; private init; }
    internal double Inset { get; private init; }

    internal static double EqualExtent(ControlList items, double spacing)
    {
        var count = 0;
        var widest = 0d;
        foreach (var item in items)
        {
            if (item.IsVisible)
            {
                count++;
                widest = Math.Max(widest, item.DesiredSize.Width);
            }
        }

        return count == 0 ? 0 : count * widest + (count - 1) * spacing;
    }

    internal static NavigationSlots Arrange(ControlList items, double available,
        double spacing, NavigationDistribution mode, double? moreWidth)
    {
        if (moreWidth is null && mode is NavigationDistribution.Auto or NavigationDistribution.Compact)
        {
            return new NavigationSlots { Visible = items.Count, Gap = spacing };
        }

        var equal = mode == NavigationDistribution.Equal;
        var count = moreWidth.HasValue ? 1 : 0;
        var width = moreWidth ?? 0;
        var widest = width;
        var visible = 0;
        foreach (var item in items)
        {
            if (!item.IsVisible)
            {
                continue;
            }

            var size = item.DesiredSize.Width;
            // The original menu pins More to the end and only requires gaps between tabs.
            var needsGap = visible > 0 || moreWidth.HasValue && mode != NavigationDistribution.Auto;
            var next = width + size + (needsGap ? spacing : 0);
            if (equal)
            {
                widest = Math.Max(widest, size);
                next = (count + 1) * widest + count * spacing;
            }

            if (moreWidth.HasValue && next > available)
            {
                break;
            }

            visible++;
            count++;
            width = next;
        }

        var free = Math.Max(0, available - width);
        var extra = mode switch
        {
            NavigationDistribution.SpaceBetween when count > 1 => free / (count - 1),
            NavigationDistribution.SpaceAround when count > 0 => free / count,
            _ => 0
        };

        return new NavigationSlots
        {
            Visible = visible,
            EqualWidth = equal && count > 0 ? Math.Max(0, available - (count - 1) * spacing) / count : null,
            Gap = spacing + extra,
            Inset = mode == NavigationDistribution.SpaceAround ? extra / 2 : 0
        };
    }
}
