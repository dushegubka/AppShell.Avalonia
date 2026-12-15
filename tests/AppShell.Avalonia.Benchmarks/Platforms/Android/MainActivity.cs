using global::Android.App;
using global::Android.Content.PM;
using Avalonia.Android;

namespace AppShell.Avalonia.Benchmarks.Platforms.Android;

[Activity(
    Label = "AppShell Benchmarks",
    Theme = "@style/Theme.AppCompat.Light.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
}
