using Android.App;
using Android.Content.PM;

namespace Material3ExpressiveMaui;

/// <summary>Android entry-point activity for the Material 3 Expressive sample.</summary>
[Activity(
    Theme              = "@style/Maui.SplashTheme",
    MainLauncher       = true,
    LaunchMode         = LaunchMode.SingleTop,
    ConfigurationChanges =
        ConfigChanges.ScreenSize | ConfigChanges.Orientation |
        ConfigChanges.UiMode     | ConfigChanges.ScreenLayout |
        ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
}
