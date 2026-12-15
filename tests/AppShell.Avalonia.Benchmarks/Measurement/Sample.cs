namespace AppShell.Avalonia.Benchmarks.Measurement;

using global::AppShell.Avalonia.Benchmarks.Navigation;

internal readonly record struct Sample(
    Operation Operation,
    long ApiBytes,
    double ApiMicroseconds,
    long RenderBytes,
    double RenderMilliseconds,
    int Gen0,
    double Width,
    double Height);
