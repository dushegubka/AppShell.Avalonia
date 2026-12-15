namespace AppShell.Avalonia.Benchmarks.Measurement;

using global::AppShell.Avalonia.Benchmarks.Navigation;

internal sealed class BatchSamples
{
    private const string InvalidOrder = "Unexpected operation or duplicate measurement.";
    private const int EstimatedFramesPerOperation = 3;

    private readonly Sample[] _samples;
    private readonly List<double> _intervals;
    private int _index;

    public BatchSamples(Batch batch)
    {
        Batch = batch;
        _samples = new Sample[batch.SampleCount];
        _intervals = new List<double>(batch.SampleCount * EstimatedFramesPerOperation);
    }

    public Batch Batch { get; }
    public IReadOnlyList<Sample> Samples => _samples;
    public IReadOnlyList<double> Intervals => _intervals;
    public Operation Current => Batch.OperationAt(_index);
    public bool Measuring => _index >= Batch.WarmupCount && !IsComplete;
    public bool IsComplete => _index == Batch.WarmupCount + Batch.SampleCount;

    public void Record(Sample sample)
    {
        if (IsComplete || Current != sample.Operation)
        {
            throw new InvalidOperationException(InvalidOrder);
        }

        if (_index >= Batch.WarmupCount)
        {
            _samples[_index - Batch.WarmupCount] = sample;
        }

        _index++;
    }

    public void RecordInterval(double milliseconds)
    {
        if (Measuring)
        {
            _intervals.Add(milliseconds);
        }
    }
}
