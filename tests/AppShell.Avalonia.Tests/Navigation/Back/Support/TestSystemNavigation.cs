namespace AppShell.Avalonia.Tests.Navigation.Back.Support;

using System.Reflection;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Platform;
using global::AppShell.Avalonia.Tests.Platform;

internal sealed class TestSystemNavigation
{
    private EventHandler<RoutedEventArgs>? _backRequested;

    public TestSystemNavigation()
    {
        Feature = PlatformFeatureProxy.Wrap<ISystemNavigationManagerImpl>(Invoke);
    }

    public ISystemNavigationManagerImpl Feature { get; }

    public bool RequestBack()
    {
        var args = new RoutedEventArgs();
        _backRequested?.Invoke(this, args);
        return args.Handled;
    }

    private object? Invoke(MethodInfo method, object?[]? args)
    {
        switch (method.Name)
        {
            case "add_" + nameof(TopLevel.BackRequested):
                _backRequested += (EventHandler<RoutedEventArgs>)args![0]!;
                break;
            case "remove_" + nameof(TopLevel.BackRequested):
                _backRequested -= (EventHandler<RoutedEventArgs>)args![0]!;
                break;
        }

        return null;
    }
}
