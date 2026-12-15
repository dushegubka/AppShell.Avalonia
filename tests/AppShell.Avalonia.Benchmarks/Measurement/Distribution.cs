namespace AppShell.Avalonia.Benchmarks.Measurement;

internal readonly record struct Distribution(double Median, double P95)
{
    private const string EmptySeries = "A distribution requires at least one observation.";

    public static Distribution Calculate(IEnumerable<double> observations)
    {
        var ordered = observations.ToArray();
        if (ordered.Length == 0)
        {
            throw new ArgumentException(EmptySeries, nameof(observations));
        }

        Array.Sort(ordered);
        // Nearest rank, including the median, to match the historical navigation reports.
        return new Distribution(ordered[(ordered.Length - 1) / 2],
            ordered[(int)Math.Ceiling(ordered.Length * 0.95) - 1]);
    }
}
