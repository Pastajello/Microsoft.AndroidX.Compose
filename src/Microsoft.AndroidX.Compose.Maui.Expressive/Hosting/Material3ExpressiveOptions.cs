namespace Microsoft.AndroidX.Compose.Maui.Hosting;

/// <summary>
/// Options for <see cref="Material3ExpressiveExtensions.UseMaterial3Expressive"/>.
/// They only take effect on Android; other platforms ignore them. Change them
/// while the app runs with <see cref="Material3Expressive.Configure"/>.
/// </summary>
public sealed class Material3ExpressiveOptions
{
    /// <summary>
    /// Use the Material 3 Expressive motion scheme (bouncier springs for
    /// component animations). Defaults to <see langword="true"/>.
    /// </summary>
    public bool ExpressiveMotion { get; set; } = true;

    /// <summary>
    /// Render standard MAUI controls with Material 3 Expressive components:
    /// <c>ActivityIndicator</c> as the morphing LoadingIndicator,
    /// <c>ProgressBar</c> as the wavy progress indicator, and <c>Button</c>
    /// with a shape that morphs while pressed. Defaults to <see langword="true"/>.
    /// The Expressive controls (<c>ButtonGroup</c>, <c>SplitButton</c>,
    /// <c>FloatingToolbar</c>, <c>FabMenu</c>, ...) are always Expressive on Android.
    /// </summary>
    public bool ExpressiveComponents { get; set; } = true;

    /// <summary>
    /// Use the Material You colors derived from the wallpaper (Android 12+).
    /// Takes precedence over <see cref="SeedColor"/>. Defaults to <see langword="false"/>.
    /// </summary>
    public bool DynamicColor { get; set; }

    /// <summary>
    /// Brand color to generate the full Material 3 color scheme from. When
    /// <see langword="null"/> and <see cref="UseAppPrimaryColor"/> is on, the
    /// app's <c>Primary</c> color resource is used.
    /// </summary>
    public Color? SeedColor { get; set; }

    /// <summary>
    /// Seed the scheme from the <c>Primary</c> color resource when
    /// <see cref="SeedColor"/> is not set. Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseAppPrimaryColor { get; set; } = true;

    /// <summary>
    /// Make the app's implicit styles follow the Material 3 color scheme:
    /// drop the explicit colors the MAUI template sets on <c>Button</c>,
    /// <c>Slider</c>, <c>Switch</c>, <c>CheckBox</c>, <c>ProgressBar</c>,
    /// <c>ActivityIndicator</c>, <c>Page</c>, <c>NavigationPage</c> and
    /// <c>TabbedPage</c>, and color <c>Shell</c> (bars, tabs, flyout) with the
    /// <c>M3*</c> color resources. Colors set on individual elements still win.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseSchemeColorsInStyles { get; set; } = true;

    /// <summary>How the scheme derives its palettes from the seed. Defaults to <see cref="Material3ColorStyle.TonalSpot"/>.</summary>
    public Material3ColorStyle ColorStyle { get; set; } = Material3ColorStyle.TonalSpot;
}

/// <summary>How a seeded Material 3 color scheme derives its palettes.</summary>
public enum Material3ColorStyle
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
