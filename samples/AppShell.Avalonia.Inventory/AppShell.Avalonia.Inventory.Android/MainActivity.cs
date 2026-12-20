using global::Android.Content.PM;
using Avalonia.Android;

namespace AppShell.Avalonia.Inventory.Android;

[global::Android.App.Activity(Label = "Оборот", Theme = "@style/Theme.AppCompat.Light.NoActionBar", MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
public sealed class MainActivity : AvaloniaMainActivity
{
}
