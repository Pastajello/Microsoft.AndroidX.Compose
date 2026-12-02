using System.Collections.Concurrent;
using Google.Android.Material.Color.Utilities;
using Microsoft.AndroidX.Compose.Maui.Hosting;
using ColorScheme = AndroidX.Compose.Material3.ColorScheme;
using ComposeColor = AndroidX.Compose.Color;
using MaterialTheme = AndroidX.Compose.MaterialTheme;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace Microsoft.AndroidX.Compose.Maui.Platform;

/// <summary>
/// Builds the <see cref="MaterialTheme"/> every Compose-backed root
/// (page, navigation page, flyout) installs, from <see cref="ComposeOptions"/>:
/// motion scheme, dynamic color, or a scheme seeded from a brand color.
/// </summary>
internal static class ComposeThemeFactory
{
    static readonly ConcurrentDictionary<(int Argb, bool Dark, ComposeColorStyle Style), ColorScheme> s_schemes = new();

    /// <summary>
    /// Create the theme for <paramref name="dark"/>. Must run inside a
    /// composition lambda: it reads <see cref="ComposeOptions.Version"/> so
    /// runtime option changes recompose the page.
    /// </summary>
    internal static MaterialTheme Create(IMauiContext? context, bool dark)
    {
        var options = context?.Services.GetService<ComposeOptions>();
        if (options is null)
            return new MaterialTheme { Dark = dark, UseDynamicColor = false };

        _ = options.Version.Value;
        var theme = new MaterialTheme
        {
            Dark            = dark,
            UseDynamicColor = options.DynamicColor,
            MotionScheme    = options.MotionScheme,
        };
        if (!options.DynamicColor && options.ResolveSeedColor() is { } seed)
            theme.ColorScheme = TrySeededScheme(seed, dark, options.ColorStyle);
        return theme;
    }

    static bool s_seededSchemeFailed;

    /// <summary>
    /// <see cref="SeededScheme"/>, or <see langword="null"/> (the Material 3
    /// baseline scheme) if the internal color utilities are unavailable or
    /// changed shape in the packaged Material Components version.
    /// </summary>
    static ColorScheme? TrySeededScheme(MauiColor seed, bool dark, ComposeColorStyle style)
    {
        if (s_seededSchemeFailed)
            return null;
        try
        {
            return SeededScheme(seed, dark, style);
        }
        catch (Exception e) when (e is Java.Lang.Throwable or MissingMemberException or TypeLoadException or TypeInitializationException)
        {
            s_seededSchemeFailed = true;
            global::Android.Util.Log.Warn("Compose.Maui",
                $"Seeded Material 3 color scheme unavailable, using the baseline scheme: {e.Message}");
            return null;
        }
    }

    /// <summary>Full Material 3 color scheme (48 roles) generated from <paramref name="seed"/>.</summary>
    /// <remarks>Not inlined, so a Material color-utilities load failure is raised at this call (see <see cref="TrySeededScheme"/>).</remarks>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    internal static ColorScheme SeededScheme(MauiColor seed, bool dark, ComposeColorStyle style)
    {
        int argb = ToArgb(seed);
        return s_schemes.GetOrAdd((argb, dark, style), static key => Build(key.Argb, key.Dark, key.Style));
    }

    internal static int ToArgb(MauiColor color)
    {
        color.ToRgba(out byte r, out byte g, out byte b, out _);
        return unchecked((int)(0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b));
    }

    // The color utilities (com.google.android.material.color.utilities) are
    // what Material Components itself uses for dynamic color, but Google
    // marks them as internal API (XAOBS001): they can change between
    // Xamarin.Google.Android.Material versions, which Directory.Build.targets
    // pins. Re-check this file when bumping that package.
#pragma warning disable XAOBS001
    internal static DynamicScheme CreateDynamicScheme(int argb, bool dark, ComposeColorStyle style)
    {
        var hct = Hct.FromInt(argb)!;
        return style switch
        {
            ComposeColorStyle.Expressive => new SchemeExpressive(hct, dark, 0.0),
            ComposeColorStyle.Vibrant    => new SchemeVibrant(hct, dark, 0.0),
            ComposeColorStyle.Fidelity   => new SchemeFidelity(hct, dark, 0.0),
            _                            => new SchemeTonalSpot(hct, dark, 0.0),
        };
    }

    static ColorScheme Build(int argb, bool dark, ComposeColorStyle style)
    {
        var scheme = CreateDynamicScheme(argb, dark, style);
        var roles = new MaterialDynamicColors();
        ComposeColor C(DynamicColor? role) => ComposeColor.FromArgb(unchecked((uint)role!.GetArgb(scheme)));

        var builder = dark
            ? (Func<ColorScheme>)(() => MaterialTheme.DarkColorScheme(
                primary: C(roles.Primary()), onPrimary: C(roles.OnPrimary()),
                primaryContainer: C(roles.PrimaryContainer()), onPrimaryContainer: C(roles.OnPrimaryContainer()),
                inversePrimary: C(roles.InversePrimary()),
                secondary: C(roles.Secondary()), onSecondary: C(roles.OnSecondary()),
                secondaryContainer: C(roles.SecondaryContainer()), onSecondaryContainer: C(roles.OnSecondaryContainer()),
                tertiary: C(roles.Tertiary()), onTertiary: C(roles.OnTertiary()),
                tertiaryContainer: C(roles.TertiaryContainer()), onTertiaryContainer: C(roles.OnTertiaryContainer()),
                background: C(roles.Background()), onBackground: C(roles.OnBackground()),
                surface: C(roles.Surface()), onSurface: C(roles.OnSurface()),
                surfaceVariant: C(roles.SurfaceVariant()), onSurfaceVariant: C(roles.OnSurfaceVariant()),
                surfaceTint: C(roles.SurfaceTint()),
                inverseSurface: C(roles.InverseSurface()), inverseOnSurface: C(roles.InverseOnSurface()),
                error: C(roles.Error()), onError: C(roles.OnError()),
                errorContainer: C(roles.ErrorContainer()), onErrorContainer: C(roles.OnErrorContainer()),
                outline: C(roles.Outline()), outlineVariant: C(roles.OutlineVariant()),
                scrim: C(roles.Scrim()),
                surfaceBright: C(roles.SurfaceBright()),
                surfaceContainer: C(roles.SurfaceContainer()), surfaceContainerHigh: C(roles.SurfaceContainerHigh()),
                surfaceContainerHighest: C(roles.SurfaceContainerHighest()), surfaceContainerLow: C(roles.SurfaceContainerLow()),
                surfaceContainerLowest: C(roles.SurfaceContainerLowest()),
                surfaceDim: C(roles.SurfaceDim()),
                primaryFixed: C(roles.PrimaryFixed()), primaryFixedDim: C(roles.PrimaryFixedDim()),
                onPrimaryFixed: C(roles.OnPrimaryFixed()), onPrimaryFixedVariant: C(roles.OnPrimaryFixedVariant()),
                secondaryFixed: C(roles.SecondaryFixed()), secondaryFixedDim: C(roles.SecondaryFixedDim()),
                onSecondaryFixed: C(roles.OnSecondaryFixed()), onSecondaryFixedVariant: C(roles.OnSecondaryFixedVariant()),
                tertiaryFixed: C(roles.TertiaryFixed()), tertiaryFixedDim: C(roles.TertiaryFixedDim()),
                onTertiaryFixed: C(roles.OnTertiaryFixed()), onTertiaryFixedVariant: C(roles.OnTertiaryFixedVariant())))
            : () => MaterialTheme.LightColorScheme(
                primary: C(roles.Primary()), onPrimary: C(roles.OnPrimary()),
                primaryContainer: C(roles.PrimaryContainer()), onPrimaryContainer: C(roles.OnPrimaryContainer()),
                inversePrimary: C(roles.InversePrimary()),
                secondary: C(roles.Secondary()), onSecondary: C(roles.OnSecondary()),
                secondaryContainer: C(roles.SecondaryContainer()), onSecondaryContainer: C(roles.OnSecondaryContainer()),
                tertiary: C(roles.Tertiary()), onTertiary: C(roles.OnTertiary()),
                tertiaryContainer: C(roles.TertiaryContainer()), onTertiaryContainer: C(roles.OnTertiaryContainer()),
                background: C(roles.Background()), onBackground: C(roles.OnBackground()),
                surface: C(roles.Surface()), onSurface: C(roles.OnSurface()),
                surfaceVariant: C(roles.SurfaceVariant()), onSurfaceVariant: C(roles.OnSurfaceVariant()),
                surfaceTint: C(roles.SurfaceTint()),
                inverseSurface: C(roles.InverseSurface()), inverseOnSurface: C(roles.InverseOnSurface()),
                error: C(roles.Error()), onError: C(roles.OnError()),
                errorContainer: C(roles.ErrorContainer()), onErrorContainer: C(roles.OnErrorContainer()),
                outline: C(roles.Outline()), outlineVariant: C(roles.OutlineVariant()),
                scrim: C(roles.Scrim()),
                surfaceBright: C(roles.SurfaceBright()),
                surfaceContainer: C(roles.SurfaceContainer()), surfaceContainerHigh: C(roles.SurfaceContainerHigh()),
                surfaceContainerHighest: C(roles.SurfaceContainerHighest()), surfaceContainerLow: C(roles.SurfaceContainerLow()),
                surfaceContainerLowest: C(roles.SurfaceContainerLowest()),
                surfaceDim: C(roles.SurfaceDim()),
                primaryFixed: C(roles.PrimaryFixed()), primaryFixedDim: C(roles.PrimaryFixedDim()),
                onPrimaryFixed: C(roles.OnPrimaryFixed()), onPrimaryFixedVariant: C(roles.OnPrimaryFixedVariant()),
                secondaryFixed: C(roles.SecondaryFixed()), secondaryFixedDim: C(roles.SecondaryFixedDim()),
                onSecondaryFixed: C(roles.OnSecondaryFixed()), onSecondaryFixedVariant: C(roles.OnSecondaryFixedVariant()),
                tertiaryFixed: C(roles.TertiaryFixed()), tertiaryFixedDim: C(roles.TertiaryFixedDim()),
                onTertiaryFixed: C(roles.OnTertiaryFixed()), onTertiaryFixedVariant: C(roles.OnTertiaryFixedVariant()));
        return builder();
    }
#pragma warning restore XAOBS001
}
