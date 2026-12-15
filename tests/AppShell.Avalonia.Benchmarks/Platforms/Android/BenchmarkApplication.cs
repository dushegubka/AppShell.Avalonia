using global::Android.App;
using global::Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace AppShell.Avalonia.Benchmarks.Platforms.Android;

[Application]
public sealed class BenchmarkApplication : AvaloniaAndroidApplication<App>
{
    public BenchmarkApplication(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).WithInterFont();
}
