namespace AppShell.Avalonia.Tests.Platform;

using System.Reflection;
using System.Runtime.ExceptionServices;
using global::Avalonia;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Platform;

public class PlatformFeatureProxy : DispatchProxy
{
    private Func<MethodInfo, object?[]?, object?> _invoke = null!;

    public static IWindowImpl CreateWindow<TFeature>(TFeature feature, IInsetsManager? insets = null)
        where TFeature : class
    {
        var platform = PlatformManager.CreateWindow();
        return Wrap<IWindowImpl>((method, args) =>
        {
            if (method.Name == nameof(IOptionalFeatureProvider.TryGetFeature) &&
                args is [Type featureType])
            {
                if (featureType == typeof(TFeature))
                {
                    return feature;
                }

                if (featureType == typeof(IInsetsManager) && insets is not null)
                {
                    return insets;
                }
            }

            try
            {
                return method.Invoke(platform, args);
            }
            catch (TargetInvocationException error) when (error.InnerException is { } cause)
            {
                ExceptionDispatchInfo.Throw(cause);
                throw;
            }
        });
    }

    public static T Wrap<T>(Func<MethodInfo, object?[]?, object?> invoke) where T : class
    {
        var proxy = Create<T, PlatformFeatureProxy>();
        ((PlatformFeatureProxy)(object)proxy)._invoke = invoke;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => _invoke(targetMethod!, args);
}
