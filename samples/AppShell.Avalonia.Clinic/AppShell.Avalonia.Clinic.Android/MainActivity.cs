using Android.Content.PM;
using Avalonia.Android;

namespace AppShell.Avalonia.Clinic.Android;

[Activity(Label = "Клиника · Демо", MainLauncher = true, Icon = "@drawable/clinic",
    Theme = "@style/ClinicTheme",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
}
