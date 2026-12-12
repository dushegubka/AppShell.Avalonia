namespace AppShell.Avalonia.Tests.Overlays.SafeArea.Support;

using System.Reflection;
using global::Avalonia;
using global::Avalonia.Controls.Platform;
using global::AppShell.Avalonia.Tests.Platform;

internal sealed class TestInsets
{
    private EventHandler<SafeAreaChangedArgs>? _changed;
    private Thickness _padding;

    public TestInsets()
    {
        Feature = PlatformFeatureProxy.Wrap<IInsetsManager>(Invoke);
    }

    public IInsetsManager Feature { get; }

    public bool HasSubscriber(object target) =>
        _changed?.GetInvocationList().Any(handler => ReferenceEquals(handler.Target, target)) == true;

    public void Change(Thickness padding)
    {
        _padding = padding;
        _changed?.Invoke(this, new SafeAreaChangedArgs(padding));
    }

    private object? Invoke(MethodInfo method, object?[]? args)
    {
        switch (method.Name)
        {
            case "get_SafeAreaPadding":
                return _padding;
            case "add_SafeAreaChanged":
                _changed += (EventHandler<SafeAreaChangedArgs>)args![0]!;
                return null;
            case "remove_SafeAreaChanged":
                _changed -= (EventHandler<SafeAreaChangedArgs>)args![0]!;
                return null;
            case "get_DisplayEdgeToEdgePreference":
            case "get_DisplaysEdgeToEdge":
                return false;
            default:
                return null;
        }
    }
}
