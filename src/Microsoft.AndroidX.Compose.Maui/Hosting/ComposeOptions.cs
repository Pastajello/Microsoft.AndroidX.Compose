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

    /// <summary>
    /// Render controls with Material 3 Expressive components where one
    /// exists. Currently: <see cref="Microsoft.Maui.Controls.ActivityIndicator"/>
    /// renders as the morphing <see cref="LoadingIndicator"/> instead of
    /// <see cref="CircularProgressIndicator"/>. Defaults to
    /// <see langword="false"/>. The Expressive composables are
    /// <c>@ExperimentalMaterial3ExpressiveApi</c> in Material 3.
    /// </summary>
    public bool UseExpressiveComponents { get; set; }
}
