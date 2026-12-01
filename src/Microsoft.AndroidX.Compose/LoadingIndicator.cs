using AndroidX.Compose.Runtime;

namespace AndroidX.Compose;

/// <summary>
/// Material 3 Expressive <c>LoadingIndicator</c>: an indeterminate
/// indicator that morphs through a sequence of Material shapes. Requires
/// the Material3 1.5 payload this library ships; the underlying composable
/// is <c>@ExperimentalMaterial3ExpressiveApi</c>, so its look may change in
/// later Material 3 releases.
/// </summary>
/// <example>
/// <code>
/// new LoadingIndicator { Modifier = Modifier.Size(48) }
/// </code>
/// </example>
public sealed class LoadingIndicator : ComposableNode
{
    /// <summary>
    /// Indicator color. Leave <see langword="null"/> to use the Material 3
    /// default (the active color scheme's primary role).
    /// </summary>
    public Color? Color { get; set; }

    /// <inheritdoc/>
    public override void Render(IComposer composer) =>
        ComposeBridges.LoadingIndicator(BuildModifier(), Color, composer);
}
