#if COMPOSE_BACKEND
using Microsoft.AndroidX.Compose.Maui.Hosting;
#endif

namespace MauiBench;

/// <summary>Builds the app on the Compose backend or on stock MAUI (build switch).</summary>
public static class MauiProgram
{
    /// <summary>Builds the <see cref="MauiApp"/>.</summary>
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
#if COMPOSE_BACKEND
        builder.UseAndroidXCompose();
#endif
        return builder.Build();
    }
}
