namespace Microsoft.AndroidX.Compose.Maui.Hosting;

/// <summary>
/// Extension point for Microsoft.AndroidX.Compose.Maui.Expressive, which
/// defines the cross-platform <c>ExpressiveShape.Shape</c> attached property.
/// </summary>
internal static class ExpressiveShapeHooks
{
    /// <summary>
    /// Returns the Material shape name (MaterialShapes, e.g. <c>Cookie9Sided</c>)
    /// to clip a view to, or <see langword="null"/>.
    /// </summary>
    internal static Func<IView, string?>? ShapeName { get; set; }
}
