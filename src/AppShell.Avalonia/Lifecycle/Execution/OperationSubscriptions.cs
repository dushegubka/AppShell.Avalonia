namespace AppShell.Avalonia.Lifecycle.Execution;

using System.ComponentModel;
using global::Avalonia.Threading;

/// <summary>Subscriptions are installed on attachment and removed before cancellation on release.</summary>
internal sealed class OperationSubscriptions : IDisposable
{
    private readonly List<Func<OperationRunner, Action>> _subscribe = [];
    private readonly List<Action> _unsubscribe = [];
    private Dictionary<INotifyPropertyChanged, List<(string[] Names, bool Restart)>>? _properties;
    private int _pendingRestart;
    private int _pendingEvaluation;

    internal void Add(INotifyPropertyChanged source, string[] names, bool restart)
    {
        _properties ??= new(ReferenceEqualityComparer.Instance);
        if (!_properties.TryGetValue(source, out var filters))
        {
            filters = [];
            _properties.Add(source, filters);
        }

        filters.Add((names.ToArray(), restart));
    }

    private void Observe(OperationRunner runner, INotifyPropertyChanged source,
        List<(string[] Names, bool Restart)> filters)
    {
        // One notification can match both RestartOn and ReevaluateOn. Decide once, in either order.
        void Changed(object? sender, PropertyChangedEventArgs args)
        {
            var evaluate = false;
            foreach (var (names, restart) in filters)
            {
                if (names.Length != 0 && !string.IsNullOrEmpty(args.PropertyName) &&
                    Array.IndexOf(names, args.PropertyName) < 0)
                {
                    continue;
                }

                if (restart)
                {
                    Dispatch(runner, true);
                    return;
                }

                evaluate = true;
            }

            if (evaluate)
            {
                Dispatch(runner, false);
            }
        }

        source.PropertyChanged += Changed;
        _unsubscribe.Add(() => source.PropertyChanged -= Changed);
    }

    internal void Add<T>(IObservable<T> source) =>
        _subscribe.Add(runner => source.Subscribe(new RestartObserver<T>(runner, this)).Dispose);

    internal void Dispatch(OperationRunner runner, bool restart)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            runner.Signal(restart);
        }
        else if (restart)
        {
            if (Interlocked.Exchange(ref _pendingRestart, 1) == 0)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    Interlocked.Exchange(ref _pendingRestart, 0);
                    runner.Signal(true);
                });
            }
        }
        else if (Interlocked.Exchange(ref _pendingEvaluation, 1) == 0)
        {
            Dispatcher.UIThread.Post(() =>
            {
                Interlocked.Exchange(ref _pendingEvaluation, 0);
                runner.Signal(false);
            });
        }
    }

    internal void Connect(OperationRunner runner)
    {
        if (_properties is not null)
        {
            foreach (var (source, filters) in _properties)
            {
                Observe(runner, source, filters);
            }

            _properties = null;
        }

        foreach (var subscribe in _subscribe)
        {
            _unsubscribe.Add(subscribe(runner));
        }

        _subscribe.Clear();
    }

    public void Dispose()
    {
        List<Exception>? errors = null;
        foreach (var unsubscribe in _unsubscribe)
        {
            try
            {
                unsubscribe();
            }
            catch (Exception error)
            {
                (errors ??= []).Add(error);
            }
        }

        _unsubscribe.Clear();
        if (errors is not null)
        {
            throw new AggregateException(errors);
        }
    }
}
