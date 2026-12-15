namespace AppShell.Avalonia.Benchmarks.Reporting;

using System.Text;
using global::AppShell.Avalonia.Benchmarks.Measurement;

internal sealed record Reports(string Navigation, string Frames, string Summary)
{
    private const string InvalidRun = "Missing or incomplete measurement batch.";

    private const string RawColumns =
        "round,order,mode,operation,api_bytes,api_us,render_bytes,render_ms,gc0,width,height";

    private const string FrameColumns = "round,order,mode,gap_ms";

    private const string SummaryColumns =
        "mode,operation,count,api_p50_us,api_p95_us,render_p50_ms,render_p95_ms,api_p50_bytes,render_p50_bytes";

    public static Reports Create(IReadOnlyList<BatchSamples> batches)
    {
        if (batches.Count == 0 || batches.Any(batch => !batch.IsComplete))
        {
            throw new InvalidOperationException(InvalidRun);
        }

        var raw = new StringBuilder().AppendLine(RawColumns);
        var frames = new StringBuilder().AppendLine(FrameColumns);
        var summary = new StringBuilder().AppendLine(SummaryColumns);
        foreach (var group in batches)
        {
            var batch = group.Batch;
            foreach (var s in group.Samples)
            {
                raw.AppendLine(FormattableString.Invariant(
                    $"{batch.Round},{batch.Position},{batch.Mode},{s.Operation},{s.ApiBytes},{s.ApiMicroseconds:F3},{s.RenderBytes},{s.RenderMilliseconds:F4},{s.Gen0},{s.Width:F2},{s.Height:F2}"));
            }

            foreach (var gap in group.Intervals)
            {
                frames.AppendLine(FormattableString.Invariant(
                    $"{batch.Round},{batch.Position},{batch.Mode},{gap:F4}"));
            }
        }

        foreach (var mode in batches.GroupBy(group => group.Batch.Mode))
        {
            foreach (var series in mode.SelectMany(group => group.Samples).GroupBy(sample => sample.Operation))
            {
                var api = Distribution.Calculate(series.Select(item => item.ApiMicroseconds));
                var render = Distribution.Calculate(series.Select(item => item.RenderMilliseconds));
                var apiBytes = Distribution.Calculate(series.Select(item => (double)item.ApiBytes));
                var renderBytes = Distribution.Calculate(series.Select(item => (double)item.RenderBytes));
                summary.AppendLine(FormattableString.Invariant(
                    $"{mode.Key},{series.Key},{series.Count()},{api.Median:F3},{api.P95:F3},{render.Median:F4},{render.P95:F4},{apiBytes.Median:F0},{renderBytes.Median:F0}"));
            }
        }

        return new Reports(raw.ToString(), frames.ToString(), summary.ToString());
    }
}
