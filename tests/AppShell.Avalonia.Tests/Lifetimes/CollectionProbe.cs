namespace AppShell.Avalonia.Tests.Lifetimes;

using global::Avalonia.Headless;
using global::Avalonia.Threading;
using AwesomeAssertions;

/// <summary>Track targets only weakly. Collect off the UI thread after queued callbacks have unwound.</summary>
internal sealed class CollectionProbe
{
    private const string RetainedTargets = "the owner must release {0}";
    private readonly List<(string Name, WeakReference Target)> _targets = [];

    public void Watch(object target)
    {
        _targets.Add((target.GetType().Name, new WeakReference(target)));
    }

    public async Task VerifyReleasedAsync()
    {
        _targets.Should().NotBeEmpty();
        for (var pass = 0; pass < 3; pass++)
        {
            await Dispatcher.UIThread.InvokeAsync(static () => AvaloniaHeadlessPlatform.ForceRenderTimerTick(2),
                DispatcherPriority.Background);
            await Task.Run(Collect).WaitAsync(TimeSpan.FromSeconds(10));
            if (_targets.TrueForAll(static item => !item.Target.IsAlive))
            {
                return;
            }
        }

        var retained = _targets.Where(static item => item.Target.IsAlive)
            .Select(static item => item.Name).ToArray();
        retained.Length.Should().Be(0, RetainedTargets, string.Join(", ", retained));
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
