using Google.Android.Material.Color.Utilities;
using Microsoft.AndroidX.Compose.Maui.Hosting;
using MauiApplication = Microsoft.Maui.Controls.Application;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace Microsoft.AndroidX.Compose.Maui.Platform;

/// <summary>
/// Publishes the Material 3 color roles as MAUI resources (<c>M3Primary</c>,
/// <c>M3OnSurface</c>, <c>M3SurfaceContainer</c>, ...) so XAML outside the
/// Compose renderer — Shell chrome, stock handlers, custom styles — can use
/// the same scheme through <c>{DynamicResource M3Primary}</c>. Republished
/// when the app theme or <see cref="ComposeOptions"/> change.
/// </summary>
/// <remarks>
/// The colors are generated with Material's color utilities from the seed
/// the Compose theme uses. With <see cref="ComposeOptions.DynamicColor"/> the
/// seed is the wallpaper accent (<c>system_accent1_500</c>, Android 12+),
/// which matches the system's tonal-spot dynamic scheme closely but not
/// necessarily exactly.
/// </remarks>
internal static class MaterialColorResources
{
    /// <summary>Resource key prefix.</summary>
    internal const string Prefix = "M3";

    // Material 3 baseline scheme seed (used when no seed is configured).
    static readonly MauiColor s_baselineSeed = MauiColor.FromArgb("#6750A4");

    /// <summary>Role names without the prefix, in publish order.</summary>
    internal static IEnumerable<string> RoleNames => MaterialColorRoles.Names;

    /// <summary>Every role for <paramref name="seed"/>, keyed by role name (no prefix).</summary>
    /// <remarks>Not inlined, so a load failure in <see cref="MaterialColorRoles"/> is raised at this call.</remarks>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    internal static Dictionary<string, MauiColor> Generate(MauiColor seed, bool dark, ComposeColorStyle style) =>
        MaterialColorRoles.Generate(seed, dark, style);


    /// <summary>The seed the published colors derive from.</summary>
    internal static MauiColor EffectiveSeed(ComposeOptions options)
    {
        if (options.DynamicColor && OperatingSystem.IsAndroidVersionAtLeast(31)
            && global::Android.App.Application.Context is { } context)
        {
            int accent = context.Resources!.GetColor(global::Android.Resource.Color.SystemAccent1500, null);
            return MauiColor.FromUint(unchecked((uint)accent));
        }
        return options.ResolveSeedColor() ?? s_baselineSeed;
    }

    /// <summary>Write (or overwrite) every <c>M3*</c> key in <paramref name="resources"/>.</summary>
    internal static void Publish(ResourceDictionary resources, ComposeOptions options, bool dark)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(options);
        Dictionary<string, MauiColor> colors;
        try
        {
            colors = Generate(EffectiveSeed(options), dark, options.ColorStyle);
        }
        catch (Exception e) when (e is Java.Lang.Throwable or MissingMemberException or TypeLoadException or TypeInitializationException)
        {
            // Same internal color utilities as ComposeThemeFactory; keep the
            // app running with whatever M3* values (if any) are already set.
            global::Android.Util.Log.Warn("Compose.Maui", $"Material 3 color resources unavailable: {e.Message}");
            return;
        }
        foreach (var (name, color) in colors)
            resources[Prefix + name] = color;
    }

    static MauiApplication? s_subscribed;
    static ComposeOptions? s_options;

    /// <summary>
    /// Publish into the current application's resources and keep them in
    /// sync with its theme. No-op until the MAUI <c>Application</c> exists.
    /// </summary>
    internal static void Attach(ComposeOptions options)
    {
        if (MauiApplication.Current is not { } app)
            return;
        s_options = options;
        if (!ReferenceEquals(s_subscribed, app))
        {
            if (s_subscribed is not null)
                s_subscribed.RequestedThemeChanged -= OnThemeChanged;
            s_subscribed = app;
            app.RequestedThemeChanged += OnThemeChanged;
        }
        Publish(app.Resources, options, app.RequestedTheme == AppTheme.Dark);
    }

    static void OnThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        if (s_subscribed is { } app && s_options is { } options)
            Publish(app.Resources, options, e.RequestedTheme == AppTheme.Dark);
    }
}

/// <summary>
/// The parts of <see cref="MaterialColorResources"/> that touch Material
/// Components' internal color utilities (XAOBS001). Kept in their own class so
/// that, if an app resolves a Xamarin.Google.Android.Material version where
/// those types changed, the failure surfaces inside the callers' try/catch
/// (on first use of this class) instead of while loading
/// <see cref="MaterialColorResources"/> itself.
/// </summary>
internal static class MaterialColorRoles
{
#pragma warning disable XAOBS001 // Material color utilities: see ComposeThemeFactory.
    static readonly (string Name, Func<MaterialDynamicColors, DynamicColor?> Role)[] s_roles =
    [
        ("Primary", r => r.Primary()), ("OnPrimary", r => r.OnPrimary()),
        ("PrimaryContainer", r => r.PrimaryContainer()), ("OnPrimaryContainer", r => r.OnPrimaryContainer()),
        ("InversePrimary", r => r.InversePrimary()),
        ("Secondary", r => r.Secondary()), ("OnSecondary", r => r.OnSecondary()),
        ("SecondaryContainer", r => r.SecondaryContainer()), ("OnSecondaryContainer", r => r.OnSecondaryContainer()),
        ("Tertiary", r => r.Tertiary()), ("OnTertiary", r => r.OnTertiary()),
        ("TertiaryContainer", r => r.TertiaryContainer()), ("OnTertiaryContainer", r => r.OnTertiaryContainer()),
        ("Error", r => r.Error()), ("OnError", r => r.OnError()),
        ("ErrorContainer", r => r.ErrorContainer()), ("OnErrorContainer", r => r.OnErrorContainer()),
        ("Background", r => r.Background()), ("OnBackground", r => r.OnBackground()),
        ("Surface", r => r.Surface()), ("OnSurface", r => r.OnSurface()),
        ("SurfaceVariant", r => r.SurfaceVariant()), ("OnSurfaceVariant", r => r.OnSurfaceVariant()),
        ("SurfaceDim", r => r.SurfaceDim()), ("SurfaceBright", r => r.SurfaceBright()),
        ("SurfaceContainerLowest", r => r.SurfaceContainerLowest()), ("SurfaceContainerLow", r => r.SurfaceContainerLow()),
        ("SurfaceContainer", r => r.SurfaceContainer()), ("SurfaceContainerHigh", r => r.SurfaceContainerHigh()),
        ("SurfaceContainerHighest", r => r.SurfaceContainerHighest()),
        ("InverseSurface", r => r.InverseSurface()), ("InverseOnSurface", r => r.InverseOnSurface()),
        ("Outline", r => r.Outline()), ("OutlineVariant", r => r.OutlineVariant()),
        ("Scrim", r => r.Scrim()), ("Shadow", r => r.Shadow()), ("SurfaceTint", r => r.SurfaceTint()),
    ];

    internal static IEnumerable<string> Names => s_roles.Select(role => role.Name);

    /// <summary>Every role for <paramref name="seed"/>, keyed by role name (no prefix).</summary>
    internal static Dictionary<string, MauiColor> Generate(MauiColor seed, bool dark, ComposeColorStyle style)
    {
        var scheme = ComposeThemeFactory.CreateDynamicScheme(ComposeThemeFactory.ToArgb(seed), dark, style);
        var roles = new MaterialDynamicColors();
        var colors = new Dictionary<string, MauiColor>(s_roles.Length);
        foreach (var (name, role) in s_roles)
        {
            uint argb = unchecked((uint)role(roles)!.GetArgb(scheme));
            colors[name] = MauiColor.FromUint(argb);
        }
        return colors;
    }
#pragma warning restore XAOBS001
}
