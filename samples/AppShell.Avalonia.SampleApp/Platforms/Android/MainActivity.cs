using global::Android.App;
using global::Android.Content.PM;
using Avalonia.Android;

namespace AppShell.Avalonia.SampleApp.Platforms.Android;

[Activity(
    Label = "AppShell SampleApp",
    Theme = "@style/Theme.AppCompat.Light.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
}
