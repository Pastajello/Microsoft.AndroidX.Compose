using Microsoft.AndroidX.Compose.Maui.Hosting;
#if COMPAT_LIBRARIES
using CommunityToolkit.Maui;
#endif

namespace Material3ExpressiveMaui;

/// <summary>MAUI app entry point, shared by Android and iOS.</summary>
public static class MauiProgram
{
    /// <summary>Builds the <see cref="MauiApp"/>.</summary>
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            // Android: Jetpack Compose + Material 3 Expressive. Other platforms: no-op.
            .UseMaterial3Expressive()
#if COMPAT_LIBRARIES
            .UseMauiCommunityToolkit()
            .UseMauiCommunityToolkitMediaElement(false)
#endif
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        return builder.Build();
    }
}
