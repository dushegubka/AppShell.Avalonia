using global::Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace AppShell.Avalonia.Inventory.Android;

[global::Android.App.Application]
public sealed class Application : AvaloniaAndroidApplication<App>
{
    public Application(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
    {
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).WithInterFont();
}
