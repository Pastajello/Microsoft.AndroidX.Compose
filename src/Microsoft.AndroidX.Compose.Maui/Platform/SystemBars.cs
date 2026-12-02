using Microsoft.Maui.Platform;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace Microsoft.AndroidX.Compose.Maui.Platform;

/// <summary>
/// Status-bar icon contrast for chrome drawn behind the (edge-to-edge)
/// status bar: dark icons on light bars, light icons on dark bars. The
/// MAUI template theme pins one appearance regardless of dark mode.
/// </summary>
internal static class SystemBars
{
    /// <summary>Match the status-bar icons to a bar painted <paramref name="background"/>.</summary>
    internal static void MatchStatusBarIcons(global::Android.Content.Context? context, MauiColor background) =>
        SetLightStatusBar(context, IsLight(background));

    /// <summary><see langword="true"/> = dark icons (for a light bar).</summary>
    internal static void SetLightStatusBar(global::Android.Content.Context? context, bool lightBar)
    {
        if (context?.GetActivity()?.Window is not { } window)
            return;
        if (window.DecorView is not { } decor
            || global::AndroidX.Core.View.WindowCompat.GetInsetsController(window, decor) is not { } controller)
            return;
        if (controller.AppearanceLightStatusBars != lightBar)
            controller.AppearanceLightStatusBars = lightBar;
    }

    // Relative luminance (sRGB weights); good enough to pick icon contrast.
    internal static bool IsLight(MauiColor color) =>
        0.2126f * color.Red + 0.7152f * color.Green + 0.0722f * color.Blue > 0.5f;
}
