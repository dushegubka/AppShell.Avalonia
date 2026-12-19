namespace AppShell.Avalonia.Tests.Controls.Transitions;

using global::Avalonia.Animation.Easings;
using global::Avalonia.Threading;

internal sealed class UiThreadEasing : Easing
{
    internal int Calls { get; private set; }

    public override double Ease(double progress)
    {
        Dispatcher.UIThread.VerifyAccess();
        Calls++;
        return progress;
    }
}
