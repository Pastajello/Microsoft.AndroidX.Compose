namespace Microsoft.AndroidX.Compose.Maui.Platform;

/// <summary>
/// MAUI <see cref="Thickness"/> → Compose padding. MAUI uses <c>NaN</c>
/// components to mean "platform default" (Button and ImageButton default to
/// <see cref="Thickness"/> with NaN), and Compose rejects NaN and negative
/// padding with an IllegalArgumentException, so values must be normalized
/// before they reach PaddingValues / Modifier.padding.
/// </summary>
internal static class ThicknessMapping
{
    /// <summary>
    /// <see langword="true"/> when <paramref name="thickness"/> should use the
    /// Compose/Material default: zero or any NaN component.
    /// </summary>
    internal static bool IsDefault(this Thickness thickness) =>
        thickness == Thickness.Zero
        || double.IsNaN(thickness.Left) || double.IsNaN(thickness.Top)
        || double.IsNaN(thickness.Right) || double.IsNaN(thickness.Bottom);

    /// <summary>Component as non-negative dp (negative and infinite values clamp to 0).</summary>
    internal static global::AndroidX.Compose.Dp ToDp(double value) =>
        new(double.IsFinite(value) && value > 0 ? (float)value : 0f);
}
