using Android.App;
using Android.Content.PM;
using Android.OS;

namespace MauiBench;

/// <summary>Reads the scenario from the launching intent before MAUI creates the window.</summary>
[Activity(
    Theme = "@style/Maui.MainTheme.NoActionBar",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
        ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    /// <inheritdoc/>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Scenario.Name = Intent?.GetStringExtra("scenario") ?? Scenario.Name;
        base.OnCreate(savedInstanceState);
    }
}
