namespace Microsoft.AndroidX.Compose.Maui.Hosting;

/// <summary>
/// Extension point for Microsoft.AndroidX.Compose.Maui.Expressive, which
/// defines the cross-platform <c>ExpressiveButton.Size</c> attached property
/// that this Android-only assembly cannot reference.
/// </summary>
internal static class ExpressiveButtonHooks
{
    /// <summary>
    /// Returns the Expressive container height (dp) requested for a button,
    /// or <see langword="null"/> for the default size.
    /// </summary>
    internal static Func<IButton, float?>? ContainerHeight { get; set; }

    /// <summary>Spec horizontal content padding (dp) for an Expressive button height.</summary>
    internal static float HorizontalPadding(float height) => height switch
    {
        <= 32f  => 12f,
        <= 40f  => 16f,
        <= 56f  => 24f,
        <= 96f  => 48f,
        _       => 64f,
    };

    /// <summary>Spec label size (sp) for an Expressive button height.</summary>
    internal static int LabelSize(float height) => height switch
    {
        <= 40f  => 14,
        <= 56f  => 16,
        <= 96f  => 24,
        _       => 32,
    };
}

/// <summary>
/// Extension point for the per-control <c>ExpressiveRendering.IsEnabled</c>
/// attached property defined in Microsoft.AndroidX.Compose.Maui.Expressive.
/// </summary>
internal static class ExpressiveComponentHooks
{
    /// <summary>
    /// Per-control override of <see cref="ComposeOptions.UseExpressiveComponents"/>
    /// for Button, ProgressBar and ActivityIndicator; <see langword="null"/>
    /// result = follow the option.
    /// </summary>
    internal static Func<IView, bool?>? Override { get; set; }
}
