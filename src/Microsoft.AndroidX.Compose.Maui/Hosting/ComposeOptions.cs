using AndroidX.Compose;

namespace Microsoft.AndroidX.Compose.Maui.Hosting;

/// <summary>
/// Options for the Compose backend, configured through
/// <see cref="AppHostBuilderExtensions.UseAndroidXCompose"/>.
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
}
