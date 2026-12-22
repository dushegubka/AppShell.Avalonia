using Android.Content.PM;
using Avalonia.Android;

namespace AppShell.Avalonia.Dispatch.Android;

[global::Android.App.Activity(
    Label = "Dispatch",
    Theme = "@style/Theme.AppCompat.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.KeyboardHidden)]
public class MainActivity : AvaloniaMainActivity
{
}
