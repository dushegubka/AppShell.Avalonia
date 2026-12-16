using Android.Content.PM;
using Avalonia.Android;

namespace AppShell.Avalonia.Orbita.Android;

[Activity(
    Label = "Орбита",
    Theme = "@style/OrbitaTheme",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
}
