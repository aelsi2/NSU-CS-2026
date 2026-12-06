using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;

namespace IotSystem.Client.Android;

[Activity(
    Label = "IoT Client",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
}