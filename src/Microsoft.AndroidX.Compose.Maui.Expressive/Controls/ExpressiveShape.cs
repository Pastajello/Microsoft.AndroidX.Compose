#if !ANDROID
using Microsoft.Maui.Controls.Shapes;
#endif

namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>The Material 3 Expressive shape library (MaterialShapes).</summary>
public enum MaterialShape
{
    /// <summary>No shape clip.</summary>
    None = 0,
#pragma warning disable CS1591 // Shape names are self-describing.
    Arch, Arrow, Boom, Bun, Burst, Circle, ClamShell, Clover4Leaf, Clover8Leaf,
    Cookie12Sided, Cookie4Sided, Cookie6Sided, Cookie7Sided, Cookie9Sided, Diamond,
    Fan, Flower, Gem, Ghostish, Heart, Oval, Pentagon, Pill, PixelCircle,
    PixelTriangle, Puffy, PuffyDiamond, SemiCircle, Slanted, SoftBoom, SoftBurst,
    Square, Sunny, Triangle, VerySunny,
#pragma warning restore CS1591
}

/// <summary>
/// Attached property that clips an <see cref="Image"/> to a Material 3
/// Expressive shape. On Android with <c>UseMaterial3Expressive()</c> the image
/// is clipped to the exact MaterialShapes polygon; other platforms
/// approximate it with an ellipse (or a rounded rectangle for
/// <see cref="MaterialShape.Square"/> and <see cref="MaterialShape.Pill"/>).
/// </summary>
/// <example>
/// <code>
/// &lt;Image Source="avatar.png" WidthRequest="96" HeightRequest="96"
///        Aspect="AspectFill" m3:ExpressiveShape.Shape="Cookie9Sided" /&gt;
/// </code>
/// </example>
public static class ExpressiveShape
{
    /// <summary>Attached property for the Material shape.</summary>
    public static readonly BindableProperty ShapeProperty = BindableProperty.CreateAttached(
        "Shape", typeof(MaterialShape), typeof(ExpressiveShape), MaterialShape.None,
        propertyChanged: OnShapeChanged);

    /// <summary>Gets the Material shape of <paramref name="view"/>.</summary>
    public static MaterialShape GetShape(BindableObject view) => (MaterialShape)view.GetValue(ShapeProperty);

    /// <summary>Sets the Material shape of <paramref name="view"/>.</summary>
    public static void SetShape(BindableObject view, MaterialShape value) => view.SetValue(ShapeProperty, value);

    static void OnShapeChanged(BindableObject bindable, object oldValue, object newValue)
    {
#if !ANDROID
        // Android clips to the exact polygon in the Compose image handler.
        if (bindable is not VisualElement view)
            return;
        view.SizeChanged -= UpdateFallbackClip;
        view.SizeChanged += UpdateFallbackClip;
        UpdateFallbackClip(view, EventArgs.Empty);
#endif
    }

#if !ANDROID
    static void UpdateFallbackClip(object? sender, EventArgs e)
    {
        if (sender is not VisualElement view)
            return;
        var shape = GetShape(view);
        double w = view.Width, h = view.Height;
        if (shape == MaterialShape.None)
        {
            view.Clip = null;
            return;
        }
        if (w <= 0 || h <= 0)
            return;
        var bounds = new Rect(0, 0, w, h);
        view.Clip = shape switch
        {
            MaterialShape.Square => new RoundRectangleGeometry(new CornerRadius(Math.Min(w, h) * 0.2), bounds),
            MaterialShape.Pill   => new RoundRectangleGeometry(new CornerRadius(Math.Min(w, h) / 2), bounds),
            _                    => new EllipseGeometry(new Point(w / 2, h / 2), w / 2, h / 2),
        };
    }
#endif
}
