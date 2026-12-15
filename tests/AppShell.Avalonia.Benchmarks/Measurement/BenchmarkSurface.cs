namespace AppShell.Avalonia.Benchmarks.Measurement;

using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Benchmarks.Reporting;

internal sealed class BenchmarkSurface : Decorator
{
    private const string SmokeOption = "--smoke";
#if BENCHMARK_SMOKE
    private const bool ForceSmoke = true;
#else
    private const bool ForceSmoke = false;
#endif
    private const string MissingRoot = "No platform surface was attached.";
    private const string Success = "Measurements saved to {0}";
    private const string Failure = "Benchmark failed: {0}";
    private readonly IClassicDesktopStyleApplicationLifetime? _desktop;
    private readonly CancellationTokenSource _stop = new();

    public BenchmarkSurface(IClassicDesktopStyleApplicationLifetime? desktop)
    {
        _desktop = desktop;
        Loaded += Start;
        Unloaded += Stop;
    }

    private void Stop(object? sender, RoutedEventArgs args) => _stop.Cancel();

    private async void Start(object? sender, RoutedEventArgs args)
    {
        Loaded -= Start;
        var exitCode = 1;
        try
        {
            await RunAsync(_stop.Token);
            exitCode = 0;
        }
        catch (Exception error)
        {
            Show(string.Format(Failure, error));
        }
        finally
        {
            Unloaded -= Stop;
            _stop.Dispose();
            _desktop?.Shutdown(exitCode);
        }
    }

    private async Task RunAsync(CancellationToken token)
    {
        var root = TopLevel.GetTopLevel(this) ?? throw new InvalidOperationException(MissingRoot);
        var arguments = _desktop?.Args ?? [];
        var smoke = ForceSmoke || arguments.Contains(SmokeOption);
        var output = RunDirectory.Open(arguments);
        try
        {
            var batches = new List<BatchSamples>();
            foreach (var batch in RunPlan.Create(_desktop is not null, smoke))
            {
                token.ThrowIfCancellationRequested();
                batches.Add(await NavigationBatch.RunAsync(batch, root, this, token));
            }

            // Do not format results or perform file I/O in a measurement interval.
            var reports = await Task.Run(() => Reports.Create(batches), token);
            await output.SaveAsync(reports, smoke, token);
            Show(string.Format(Success, output.DirectoryPath));
        }
        catch (Exception error)
        {
            await output.FailAsync(error);
            throw;
        }
    }

    private void Show(string message)
    {
        Console.WriteLine(message);
        Child = new TextBlock { Text = message, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
    }
}
