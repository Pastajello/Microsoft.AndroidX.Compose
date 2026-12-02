using AndroidX.Compose;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace Microsoft.AndroidX.Compose.Maui.Hosting;

/// <summary>
/// Options for the Compose backend, configured through
/// <see cref="AppHostBuilderExtensions.UseAndroidXCompose"/>.
/// Theme-related options can also be changed while the app runs with
/// <see cref="Update"/>.
/// </summary>
public sealed class ComposeOptions
{
    /// <summary>
    /// Material 3 motion scheme every Compose-backed page installs.
    /// Defaults to <see cref="MaterialMotionScheme.Standard"/>, which
    /// keeps the existing behavior. <see cref="MaterialMotionScheme.Expressive"/>
    /// switches Material 3 components to the Expressive spring specs
    /// (motion only — shapes and sizes follow each component's defaults).
    /// </summary>
    public MaterialMotionScheme MotionScheme { get; set; } = MaterialMotionScheme.Standard;

    /// <summary>
    /// Render controls with Material 3 Expressive components where one
    /// exists: <see cref="Microsoft.Maui.Controls.ActivityIndicator"/> as the
    /// morphing <see cref="LoadingIndicator"/>,
    /// <see cref="Microsoft.Maui.Controls.ProgressBar"/> as the wavy linear
    /// progress indicator, and <see cref="Microsoft.Maui.Controls.Button"/>
    /// with a shape that morphs while pressed (buttons with a stroke keep the
    /// standard button). Defaults to <see langword="false"/>. The Expressive
    /// composables are <c>@ExperimentalMaterial3ExpressiveApi</c> in Material 3.
    /// </summary>
    public bool UseExpressiveComponents { get; set; }

    /// <summary>
    /// Use the Material You dynamic color scheme derived from the wallpaper
    /// (Android 12 and later; older versions fall back to the seeded or
    /// baseline scheme). Takes precedence over <see cref="SeedColor"/>.
    /// Defaults to <see langword="false"/>.
    /// </summary>
    public bool DynamicColor { get; set; }

    /// <summary>
    /// Color to generate the full Material 3 color scheme from (all 48
    /// roles, light and dark), using <see cref="ColorStyle"/>. When
    /// <see langword="null"/> and <see cref="UseApplicationPrimaryAsSeed"/>
    /// is on, the app's <c>Primary</c> color resource is used; otherwise the
    /// Material 3 baseline scheme applies.
    /// </summary>
    public MauiColor? SeedColor { get; set; }

    /// <summary>
    /// When <see cref="SeedColor"/> is not set, seed the scheme from the
    /// <c>Primary</c> color in <c>Application.Resources</c> (the MAUI
    /// template defines it in <c>Colors.xaml</c>). Defaults to <see langword="false"/>.
    /// </summary>
    public bool UseApplicationPrimaryAsSeed { get; set; }

    /// <summary>How a seeded scheme derives its palettes. Defaults to <see cref="ComposeColorStyle.TonalSpot"/>.</summary>
    public ComposeColorStyle ColorStyle { get; set; } = ComposeColorStyle.TonalSpot;

    /// <summary>
    /// Publish the Material 3 color roles as application resources
    /// (<c>M3Primary</c>, <c>M3OnSurface</c>, <c>M3SurfaceContainer</c>, ...)
    /// for XAML the Compose renderer doesn't draw, such as Shell chrome:
    /// <c>{DynamicResource M3Surface}</c>. They follow the app theme and
    /// <see cref="Update"/>. Defaults to <see langword="false"/>.
    /// </summary>
    public bool PublishColorResources { get; set; }

    /// <summary>Bumped by <see cref="Update"/>; read by the theme factory so pages recompose.</summary>
    internal MutableState<int> Version { get; } = new(0);

    /// <summary>
    /// Change options while the app runs. Compose-backed pages pick up
    /// theme changes (<see cref="MotionScheme"/>, <see cref="DynamicColor"/>,
    /// <see cref="SeedColor"/>, <see cref="UseApplicationPrimaryAsSeed"/>,
    /// <see cref="ColorStyle"/>) immediately.
    /// </summary>
    /// <param name="change">Callback that mutates the options.</param>
    public void Update(Action<ComposeOptions> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        change(this);
        Version.Value++;
        if (PublishColorResources)
            Platform.MaterialColorResources.Attach(this);
    }

    /// <summary>The seed in effect, or <see langword="null"/> for the baseline scheme.</summary>
    internal MauiColor? ResolveSeedColor()
    {
        if (SeedColor is not null)
            return SeedColor;
        if (UseApplicationPrimaryAsSeed
            && Microsoft.Maui.Controls.Application.Current?.Resources is { } resources
            && resources.TryGetValue("Primary", out var value)
            && value is MauiColor primary)
            return primary;
        return null;
    }

    /// <summary>
    /// Whether <paramref name="view"/> renders as its Material 3 Expressive
    /// component: the per-control override (<see cref="ExpressiveComponentHooks.Override"/>)
    /// if set, else <see cref="UseExpressiveComponents"/>.
    /// </summary>
    internal static bool ExpressiveComponentsEnabled(IMauiContext? context, IView? view) =>
        (view is null ? null : ExpressiveComponentHooks.Override?.Invoke(view))
        ?? context?.Services.GetService<ComposeOptions>()?.UseExpressiveComponents == true;
}

/// <summary>How a seeded Material 3 color scheme derives its palettes from the seed color.</summary>
public enum ComposeColorStyle
{
    /// <summary>Material 3 default: calm palettes close to the seed hue.</summary>
    TonalSpot = 0,

    /// <summary>Material 3 Expressive: playful, hue-shifted palettes.</summary>
    Expressive = 1,

    /// <summary>Maximum colorfulness around the seed hue.</summary>
    Vibrant = 2,

    /// <summary>Keeps the seed color itself as close as possible.</summary>
    Fidelity = 3,
}
