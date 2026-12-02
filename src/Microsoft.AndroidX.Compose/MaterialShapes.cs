using System.Collections.Concurrent;
using Android.Runtime;
using AndroidX.Compose.Runtime;

namespace AndroidX.Compose;

/// <summary>
/// The Material 3 Expressive shape library (<c>MaterialShapes</c>,
/// Material3 1.5.0): 35 rounded polygons such as <c>Cookie9Sided</c>,
/// <c>Clover4Leaf</c> or <c>Sunny</c>.
/// </summary>
internal static class MaterialShapeLibrary
{
    /// <summary>Shape names, as in <c>MaterialShapes.Companion.get&lt;Name&gt;()</c>.</summary>
    internal static readonly string[] Names =
    [
        "Arch", "Arrow", "Boom", "Bun", "Burst", "Circle", "ClamShell", "Clover4Leaf",
        "Clover8Leaf", "Cookie12Sided", "Cookie4Sided", "Cookie6Sided", "Cookie7Sided",
        "Cookie9Sided", "Diamond", "Fan", "Flower", "Gem", "Ghostish", "Heart", "Oval",
        "Pentagon", "Pill", "PixelCircle", "PixelTriangle", "Puffy", "PuffyDiamond",
        "SemiCircle", "Slanted", "SoftBoom", "SoftBurst", "Square", "Sunny", "Triangle",
        "VerySunny",
    ];

    static readonly ConcurrentDictionary<string, Java.Lang.Object> s_polygons = new(StringComparer.Ordinal);

    /// <summary>The canonical name for <paramref name="name"/> (case-insensitive), or <see langword="null"/>.</summary>
    internal static string? Canonical(string? name) =>
        name is null ? null : Array.Find(Names, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A Compose <see cref="Shape"/> for the named MaterialShapes polygon, or
    /// <see langword="null"/> for an unknown or missing name. Composable: call
    /// it during composition (it uses <c>toShape</c>, which remembers the shape).
    /// </summary>
    internal static Shape? ToShape(string? name, IComposer composer) =>
        Polygon(name) is { } polygon
            ? Shape.FromHandle(ComposeBridges.MaterialShapeToShapeJvm(polygon.Handle, composer), JniHandleOwnership.TransferLocalRef)
            : null;

    /// <summary>The <c>RoundedPolygon</c> for <paramref name="name"/>, or <see langword="null"/> for an unknown name.</summary>
    internal static Java.Lang.Object? Polygon(string? name) =>
        Canonical(name) is { } canonical ? s_polygons.GetOrAdd(canonical, Load) : null;

    // Why manual JNI: the getters live on the MaterialShapes.Companion object,
    // reached through a static field of another class, which [ComposeBridge]
    // does not model.
    static Java.Lang.Object Load(string name)
    {
        IntPtr shapesClass = JNIEnv.FindClass("androidx/compose/material3/MaterialShapes");
        IntPtr companionField = JNIEnv.GetStaticFieldID(shapesClass, "Companion",
            "Landroidx/compose/material3/MaterialShapes$Companion;");
        IntPtr companion = JNIEnv.GetStaticObjectField(shapesClass, companionField);
        try
        {
            IntPtr companionClass = JNIEnv.FindClass("androidx/compose/material3/MaterialShapes$Companion");
            IntPtr getter = JNIEnv.GetMethodID(companionClass, "get" + name,
                "()Landroidx/graphics/shapes/RoundedPolygon;");
            IntPtr polygon = JNIEnv.CallObjectMethod(companion, getter);
            return new Java.Lang.Object(polygon, JniHandleOwnership.TransferLocalRef);
        }
        finally
        {
            JNIEnv.DeleteLocalRef(companion);
        }
    }
}
