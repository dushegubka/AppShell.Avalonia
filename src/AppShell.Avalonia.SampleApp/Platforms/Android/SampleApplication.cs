using global::Android.App;
using global::Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace AppShell.Avalonia.SampleApp.Platforms.Android;

[Application]
public sealed class SampleApplication : AvaloniaAndroidApplication<App>
{
    public SampleApplication(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).WithInterFont();
}
