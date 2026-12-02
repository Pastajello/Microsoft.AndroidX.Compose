using Foundation;

namespace Material3ExpressiveMaui;

/// <summary>iOS application delegate hosting the MAUI runtime.</summary>
[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    /// <inheritdoc/>
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
