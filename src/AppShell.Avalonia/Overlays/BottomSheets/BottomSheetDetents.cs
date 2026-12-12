namespace AppShell.Avalonia.Overlays.BottomSheets;

/// <summary>Ordered fractions of the available sheet viewport, with an initial selection.</summary>
public sealed class BottomSheetDetents
{
    private const string InvalidFractions = "Supply at least two strictly increasing fractions in (0, 1].";

    public BottomSheetDetents(IEnumerable<double> fractions, int initialIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(fractions);
        var heights = fractions.ToArray();
        if (heights.Length < 2)
        {
            throw new ArgumentException(InvalidFractions, nameof(fractions));
        }

        var previous = 0d;
        foreach (var height in heights)
        {
            if (!double.IsFinite(height) || height <= previous || height > 1)
            {
                throw new ArgumentException(InvalidFractions, nameof(fractions));
            }

            previous = height;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(initialIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(initialIndex, heights.Length);
        Fractions = Array.AsReadOnly(heights);
        InitialIndex = initialIndex;
    }

    public IReadOnlyList<double> Fractions { get; }
    public int InitialIndex { get; }
}
