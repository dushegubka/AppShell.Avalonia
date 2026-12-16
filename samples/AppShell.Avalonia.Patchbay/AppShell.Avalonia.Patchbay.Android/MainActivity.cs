using Android.Content.PM;
using Avalonia.Android;

namespace AppShell.Avalonia.Patchbay.Android;

[Activity(Label = "Patchbay", MainLauncher = true, Icon = "@drawable/patchbay",
    Theme = "@style/PatchbayTheme",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
}
