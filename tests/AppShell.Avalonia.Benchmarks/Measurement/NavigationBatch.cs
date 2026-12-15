namespace AppShell.Avalonia.Benchmarks.Measurement;

using System.Diagnostics;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Benchmarks.Navigation;

internal sealed class NavigationBatch
{
    private const string Overlap = "The previous command did not finish.";
    private const string Caption = "{0}  ·  {1}";
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(45);

    private readonly Button _trigger = new()
        { HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch };

    private readonly RoutedEventArgs _click = new(Button.ClickEvent);
    private readonly BatchSamples _samples;
    private readonly Action<TimeSpan> _frame;
    private readonly Action _next;
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TopLevel _root;
    private readonly NavigationCase _case;
    private long _previousFrame;
    private long _input;
    private long _bytes;
    private long _start;
    private long _end;
    private long _apiBytes;
    private int _collections;
    private bool _started;
    private RenderPoint _paint;
    private Task? _pending;

    private NavigationBatch(Batch batch, TopLevel root)
    {
        _root = root;
        _samples = new BatchSamples(batch);
        _frame = OnFrame;
        _next = Next;
        _trigger.Content = string.Format(Caption, batch.Mode, batch.Round + 1);
        _case = new NavigationCase(batch.Mode, root, OnRender);
    }

    public static async Task<BatchSamples> RunAsync(Batch batch, TopLevel root, Decorator slot,
        CancellationToken token)
    {
        var run = new NavigationBatch(batch, root);
        await using var scenario = run._case;
        DockPanel.SetDock(run._trigger, Dock.Top);
        run._trigger.Click += run.OnClick;
        try
        {
            slot.Child = new DockPanel { Children = { run._trigger, scenario.Tabs } };
            root.RequestAnimationFrame(run._frame);
            await run._completion.Task.WaitAsync(_timeout, token);
            return run._samples;
        }
        finally
        {
            run._completion.TrySetCanceled();
            run._trigger.Click -= run.OnClick;
            // The native API has no cancellation token. Drain a pending operation before detaching its page.
            try
            {
                if (run._pending is { IsCompleted: false } pending)
                {
                    await pending.WaitAsync(_timeout);
                }
            }
            finally
            {
                slot.Child = null;
            }
        }
    }

    private void OnFrame(TimeSpan time)
    {
        if (_completion.Task.IsCompleted)
        {
            return;
        }

        if (!_started)
        {
            _started = true;
            Dispatcher.UIThread.Post(_next, DispatcherPriority.Input);
        }

        if (_samples.Measuring)
        {
            var now = Stopwatch.GetTimestamp();
            if (_previousFrame != 0)
            {
                _samples.RecordInterval(Stopwatch.GetElapsedTime(_previousFrame, now).TotalMilliseconds);
            }

            _previousFrame = now;
        }

        _root.RequestAnimationFrame(_frame);
    }

    private void Next()
    {
        if (_completion.Task.IsCompleted)
        {
            return;
        }

        if (_samples.IsComplete)
        {
            _completion.TrySetResult();
            return;
        }

        _input = Stopwatch.GetTimestamp();
        _trigger.RaiseEvent(_click);
    }

    private async void OnClick(object? sender, RoutedEventArgs args)
    {
        // Ignore actual pointer clicks on the probe button.
        if (!ReferenceEquals(args, _click))
        {
            return;
        }

        try
        {
            if (_start != 0)
            {
                throw new InvalidOperationException(Overlap);
            }

            var operation = _samples.Current;
            _collections = GC.CollectionCount(0);
            _bytes = GC.GetAllocatedBytesForCurrentThread();
            _start = Stopwatch.GetTimestamp();
            var task = _case.ExecuteAsync(operation);
            _pending = task;
            var result = await task;
            _end = Stopwatch.GetTimestamp();
            _apiBytes = GC.GetAllocatedBytesForCurrentThread() - _bytes;
            if (_completion.Task.IsCompleted)
            {
                return;
            }

            _case.Validate(operation, result);
            if (_paint.Timestamp == 0)
            {
                // Refusals leave the original page unchanged, so they need an explicit repaint.
                _case.Target.InvalidateVisual();
            }
            else
            {
                FinishSample();
            }
        }
        catch (Exception error)
        {
            _completion.TrySetException(error);
        }
    }

    private void OnRender(RenderMarker target)
    {
        if (_start == 0 || _completion.Task.IsCompleted || !ReferenceEquals(_case.Target, target))
        {
            return;
        }

        _paint.Capture(_samples.Current, _end != 0, Stopwatch.GetTimestamp(),
            GC.GetAllocatedBytesForCurrentThread() - _bytes, GC.CollectionCount(0) - _collections);
        if (_end != 0)
        {
            FinishSample();
        }
    }

    private void FinishSample()
    {
        try
        {
            _case.ValidateLayout();
            var bounds = _case.Target.Bounds;
            _samples.Record(new Sample(_samples.Current, _apiBytes,
                Stopwatch.GetElapsedTime(_start, _end).TotalMicroseconds,
                _paint.Bytes, Stopwatch.GetElapsedTime(_input, _paint.Timestamp).TotalMilliseconds,
                _paint.Gen0, bounds.Width, bounds.Height));
            _start = 0;
            _end = 0;
            _paint = default;
            _pending = null;
            Dispatcher.UIThread.Post(_next, DispatcherPriority.Input);
        }
        catch (Exception error)
        {
            _completion.TrySetException(error);
        }
    }
}
