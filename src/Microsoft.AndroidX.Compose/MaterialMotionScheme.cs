namespace AndroidX.Compose;

/// <summary>
/// Which Material 3 motion scheme a <see cref="MaterialTheme"/> installs.
/// The motion scheme supplies the spring specs that Material 3 components
/// read for their spatial (movement, size, shape) and effects (color,
/// opacity) animations.
/// </summary>
public enum MaterialMotionScheme
{
    /// <summary>
    /// Material 3 standard motion: the calmer, more damped springs of the
    /// baseline design language. This is the default and keeps the
    /// behavior of <see cref="MaterialTheme"/> unchanged.
    /// </summary>
    Standard = 0,

    /// <summary>
    /// Material 3 Expressive motion: bouncier, more energetic springs.
    /// The theme is installed through Compose's
    /// <c>MaterialExpressiveTheme</c> (<c>@ExperimentalMaterial3ExpressiveApi</c>),
    /// so the underlying Compose API may change in future Material 3
    /// releases.
    /// </summary>
    Expressive = 1,
}
