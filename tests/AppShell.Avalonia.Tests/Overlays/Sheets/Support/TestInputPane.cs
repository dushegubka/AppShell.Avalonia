namespace AppShell.Avalonia.Tests.Overlays.Sheets.Support;

using System.Reflection;
using global::AppShell.Avalonia.Tests.Platform;
using global::Avalonia;
using global::Avalonia.Controls.Platform;

internal sealed class TestInputPane
{
    private Rect _occlusion;
    private EventHandler<InputPaneStateEventArgs>? _changed;

    public TestInputPane()
    {
        Feature = PlatformFeatureProxy.Wrap<IInputPane>(Invoke);
    }

    public IInputPane Feature { get; }

    private InputPaneState State => _occlusion.Height > 0 ? InputPaneState.Open : InputPaneState.Closed;

    public void SetOcclusion(Rect bounds, bool notify = true, TimeSpan duration = default)
    {
        var previous = _occlusion;
        _occlusion = bounds;
        if (notify)
        {
            _changed?.Invoke(this, new InputPaneStateEventArgs(State, previous, bounds, duration, null));
        }
    }

    private object? Invoke(MethodInfo method, object?[]? args)
    {
        switch (method.Name)
        {
            case "get_" + nameof(IInputPane.State):
                return State;
            case "get_" + nameof(IInputPane.OccludedRect):
                return _occlusion;
            case "add_" + nameof(IInputPane.StateChanged):
                _changed += (EventHandler<InputPaneStateEventArgs>)args![0]!;
                return null;
            case "remove_" + nameof(IInputPane.StateChanged):
                _changed -= (EventHandler<InputPaneStateEventArgs>)args![0]!;
                return null;
            default:
                return null;
        }
    }
}
