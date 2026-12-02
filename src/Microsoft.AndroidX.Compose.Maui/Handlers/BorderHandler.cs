using AndroidX.Compose;
using AndroidX.Compose.Runtime;
using Microsoft.AndroidX.Compose.Maui.Platform;
using Microsoft.Maui.Handlers;
using ComposeColor       = AndroidX.Compose.Color;
using MauiBorder         = Microsoft.Maui.Controls.Border;
using MauiBorderShape    = Microsoft.Maui.Controls.Shapes;
using MauiLineCap        = Microsoft.Maui.Graphics.LineCap;
using MauiLineJoin       = Microsoft.Maui.Graphics.LineJoin;

namespace Microsoft.AndroidX.Compose.Maui.Handlers;

/// <summary>
/// MAUI <see cref="Microsoft.Maui.Controls.Border"/> handler that
/// renders as a Compose <see cref="Box"/> with a single
/// <c>Modifier.Border(...).Background(...).Clip(...)</c> chain.
/// Folds into the page's single composition via
/// <see cref="ComposeElementHandler{TVirtualView}"/> /
/// <see cref="IComposeHandler"/>.
/// </summary>
/// <remarks>
/// <para><c>StrokeShape</c> mapping:</para>
/// <list type="bullet">
///   <item><description><c>RoundRectangle</c> →
///     <see cref="RoundedCornerShape"/> using the X-radius of the
///     four corners (Compose's <c>RoundedCornerShape</c> takes per-corner
///     <see cref="Dp"/>s; we pull <c>CornerRadius.TopLeft</c> etc.).</description></item>
///   <item><description><c>Ellipse</c> →
///     <c>RoundedCornerShape(50)</c> (50 % rounded — fully circular for
///     square layouts; ellipse for rectangular ones).</description></item>
///   <item><description><c>Rectangle</c> / <c>null</c> → no clip.</description></item>
/// </list>
///
/// <para><c>Stroke</c> only honours <c>SolidPaint</c>; gradient/image
/// brushes silently drop the stroke (mirrors stock MAUI's Android
/// border drawable, which has the same constraint).</para>
///
/// <para><strong>Dashed-stroke geometry</strong>
/// (<see cref="MauiBorder.StrokeDashPattern"/>,
/// <see cref="MauiBorder.StrokeDashOffset"/>,
/// <see cref="MauiBorder.StrokeLineCap"/>,
/// <see cref="MauiBorder.StrokeLineJoin"/>,
/// <see cref="MauiBorder.StrokeMiterLimit"/>) can't be expressed via
/// Compose's <c>Modifier.border</c> (solid-only). When any of those
/// properties diverges from the defaults the handler switches to a
/// <c>Modifier.drawBehind</c> path driven by
/// <see cref="BorderStrokeDrawCallback"/>, which paints the stroke
/// directly via <see cref="Android.Graphics.Paint"/> +
/// <see cref="Android.Graphics.DashPathEffect"/>. The fast path
/// continues to use <c>Modifier.Border</c> for trivial solid borders so
/// the simple case still benefits from Compose's stroke renderer.</para>
/// </remarks>
public partial class BorderHandler : ComposeElementHandler<MauiBorder>
{
    /// <summary>
    /// Property mapper that forwards MAUI <see cref="MauiBorder"/>
    /// changes to the Compose-backed <see cref="ComposeView"/>.
    /// </summary>
    public static IPropertyMapper<MauiBorder, BorderHandler> Mapper =
        new PropertyMapper<MauiBorder, BorderHandler>(ViewHandler.ViewMapper)
        {
            [nameof(MauiBorder.Stroke)]                     = MapStroke,
            [nameof(MauiBorder.StrokeThickness)]            = MapStrokeThickness,
            [nameof(MauiBorder.StrokeShape)]                = MapShape,
            // Stock MAUI exposes the abstract IBorderStroke.Shape key as
            // a separate string. Aliased here so MAUI's PropertyMapper
            // looks up "Shape" and routes to the same handler.
            ["Shape"]                                       = MapShape,
            ["Content"]                                     = MapContent,
            [nameof(IPadding.Padding)]                      = MapPadding,
            [nameof(IView.Background)]                      = MapBackground,
            // Dashed-stroke / cap / join / miter geometry — Compose's
            // Modifier.border can't express any of these, so the handler
            // switches to a Modifier.drawBehind path driven by
            // BorderStrokeDrawCallback when any of these diverge from
            // the trivial solid-border defaults.
            [nameof(MauiBorder.StrokeDashPattern)]          = MapStrokeDashPattern,
            [nameof(MauiBorder.StrokeDashOffset)]           = MapStrokeDashOffset,
            [nameof(MauiBorder.StrokeLineCap)]              = MapStrokeLineCap,
            [nameof(MauiBorder.StrokeLineJoin)]             = MapStrokeLineJoin,
            [nameof(MauiBorder.StrokeMiterLimit)]           = MapStrokeMiterLimit,
        };

    /// <summary>Command mapper (inherits view-level commands; no extras).</summary>
    public static CommandMapper<MauiBorder, BorderHandler> CommandMapper =
        new(ViewCommandMapper);

    readonly MutableState<long?> _strokeColor    = new((long?)null);
    readonly MutableState<float> _strokeWidth    = new(0f);
    readonly MutableState<long?> _backgroundColor = new((long?)null);
    // Shape (IShape) and Padding (Thickness) are reference / struct types
    // not allowed in MutableState<T>. Bump version slots and re-read live.
    readonly MutableState<int>   _shapeVersion   = new(0);
    readonly MutableState<int>   _paddingVersion = new(0);
    readonly MutableState<int>   _contentVersion = new(0);
    // Dashed-stroke geometry version slot — bumped from any of the five
    // MapStroke* mappers below. The actual values live as fields on
    // `_strokeDrawCallback` and are re-read inside `BuildNode` (which
    // pushes them into the JCW just before the draw lambda is set).
    readonly MutableState<int>   _strokeGeometryVersion = new(0);

    // Allocated once per handler instance so the JNI peer (and the
    // backing Paint) survives every recomposition. Mappers mutate the
    // fields in place; BuildNode reconfigures the rest just before
    // taking it on the modifier chain.
    readonly BorderStrokeDrawCallback _strokeDrawCallback = new();

    /// <summary>Construct a handler with the default mappers.</summary>
    public BorderHandler() : base(Mapper, CommandMapper) { }

    /// <summary>Construct a handler with custom mappers.</summary>
    public BorderHandler(IPropertyMapper? mapper, CommandMapper? commandMapper = null)
        : base(mapper ?? Mapper, commandMapper ?? CommandMapper) { }

    /// <inheritdoc/>
    public override ComposableNode BuildNode(IComposer composer)
    {
        // Subscribe to live-read slots so a Padding/StrokeShape/Content
        // change recomposes the Box.
        _ = _shapeVersion.Value;
        SubscribeToViewProperties();
        _ = _paddingVersion.Value;
        _ = _contentVersion.Value;
        _ = _strokeGeometryVersion.Value;

        var context = MauiContext
            ?? throw new InvalidOperationException("MauiContext not set on BorderHandler.");

        var border = (Microsoft.Maui.Controls.Border?)VirtualView
            ?? throw new InvalidOperationException("VirtualView not set on BorderHandler.");
        var padding = (border as IPadding)?.Padding ?? Thickness.Zero;
        var width   = _strokeWidth.Value;
        var stroke  = _strokeColor.Value;
        var bg      = _backgroundColor.Value;
        var shape   = ResolveShape(border.StrokeShape);

        // WidthRequest / HeightRequest bound the border (and its content)
        // before the clip, background and stroke paint it. Without them a
        // Fill-aligned child (a Label) would stretch the border across the
        // whole row (e.g. CommunityToolkit's AvatarView, a Border subclass).
        // Cross-cutting view properties (IsVisible, Opacity, transforms,
        // Shadow) go outermost, like every other Compose-backed handler.
        Modifier? modifier = Modifier.Companion.ApplyViewProperties(border);
        if (HasSizeRequest(border))
            modifier = modifier.ApplySizeRequest(border);
        if (shape is not null)
            modifier = (modifier ?? Modifier.Companion).Clip(shape);
        if (bg.HasValue)
            modifier = (modifier ?? Modifier.Companion)
                .Background(ComposeColor.FromPacked(bg.Value), shape);
        if (stroke.HasValue && width > 0f)
        {
            // Custom geometry (dashes / non-default cap / join / miter)
            // can't be expressed via Modifier.border, which paints a
            // solid stroke only. Switch to a Paint+Canvas drawBehind
            // path when any of the five geometry knobs diverge from
            // the trivial defaults.
            if (HasCustomStrokeGeometry(border))
            {
                ConfigureStrokeDrawCallback(border, width);
                modifier = (modifier ?? Modifier.Companion).DrawBehind(_strokeDrawCallback);
            }
            else
            {
                modifier = (modifier ?? Modifier.Companion)
                    .Border(new Dp(width), ComposeColor.FromPacked(stroke.Value), shape);
            }
        }
        if (padding != Thickness.Zero)
        {
            modifier = (modifier ?? Modifier.Companion).Padding(
                start:  new Dp((float)padding.Left),
                top:    new Dp((float)padding.Top),
                end:    new Dp((float)padding.Right),
                bottom: new Dp((float)padding.Bottom));
        }

        var box = new Box();
        modifier = (modifier ?? Modifier.Companion).ApplyGestures(border, context).ApplySemantics(border);
        box.Modifier = modifier;

        // Walk the Border's content (IContentView.PresentedContent)
        // through the same ComposeWalker pipeline used by Page /
        // ContentView.
        if ((border as IContentView)?.PresentedContent is { } content)
            box.Add(c => AlignInBorder(ComposeWalker.Render(content, c, context), content, border));

        return box;
    }

    // MAUI positions a Border's content by the content's HorizontalOptions /
    // VerticalOptions. Center/End wrap the content in a Box carrying
    // BoxScope.align (evaluated in this Box's scope). Fill on an axis the
    // Border has a size request for stretches the content to that size, so
    // e.g. a Label's VerticalTextAlignment can center it (CommunityToolkit's
    // AvatarView); without a size request Fill keeps the content's own size,
    // as the Border itself wraps its content then.
    static ComposableNode AlignInBorder(ComposableNode node, IView content, Microsoft.Maui.Controls.VisualElement border)
    {
        var h = content.HorizontalLayoutAlignment;
        var v = content.VerticalLayoutAlignment;
        int x = h switch
        {
            Microsoft.Maui.Primitives.LayoutAlignment.Center => 1,
            Microsoft.Maui.Primitives.LayoutAlignment.End    => 2,
            _ => 0,
        };
        int y = v switch
        {
            Microsoft.Maui.Primitives.LayoutAlignment.Center => 1,
            Microsoft.Maui.Primitives.LayoutAlignment.End    => 2,
            _ => 0,
        };
        bool fillWidth  = h == Microsoft.Maui.Primitives.LayoutAlignment.Fill && border.WidthRequest >= 0d;
        bool fillHeight = v == Microsoft.Maui.Primitives.LayoutAlignment.Fill && border.HeightRequest >= 0d;
        if (x == 0 && y == 0 && !fillWidth && !fillHeight)
            return node;

        var modifier = Modifier.Companion;
        if (x != 0 || y != 0)
        {
            modifier = modifier.Align((y, x) switch
            {
                (0, 0) => Alignment.TopStart,
                (0, 1) => Alignment.TopCenter,
                (0, 2) => Alignment.TopEnd,
                (1, 0) => Alignment.CenterStart,
                (1, 1) => Alignment.Center,
                (1, 2) => Alignment.CenterEnd,
                (2, 0) => Alignment.BottomStart,
                (2, 1) => Alignment.BottomCenter,
                _      => Alignment.BottomEnd,
            });
        }
        if (fillWidth)
            modifier = modifier.FillMaxWidth();
        if (fillHeight)
            modifier = modifier.FillMaxHeight();
        // propagateMinConstraints hands the filled size down as the content's
        // minimum, which is what Fill means for MAUI content.
        var wrapper = new Box(propagateMinConstraints: fillWidth || fillHeight) { Modifier = modifier };
        wrapper.Add(node);
        return wrapper;
    }

    static bool HasSizeRequest(Microsoft.Maui.Controls.VisualElement view) =>
        view.WidthRequest >= 0d || view.HeightRequest >= 0d;

    /// <summary>
    /// Resolve <c>Border.StrokeShape</c> (IShape) to a Compose
    /// <see cref="Shape"/> handle. Pattern-matches the three concrete
    /// shape types MAUI ships in <c>Microsoft.Maui.Controls.Shapes</c>.
    /// </summary>
    static Shape? ResolveShape(Microsoft.Maui.Graphics.IShape? shape) => shape switch
    {
        MauiBorderShape.RoundRectangle rr =>
            // CornerRadius is per-corner in DIPs.  Compose's
            // RoundedCornerShape takes (topStart, topEnd, bottomEnd,
            // bottomStart) in Dp.
            new RoundedCornerShape(
                topStart:    new Dp((float)rr.CornerRadius.TopLeft),
                topEnd:      new Dp((float)rr.CornerRadius.TopRight),
                bottomEnd:   new Dp((float)rr.CornerRadius.BottomRight),
                bottomStart: new Dp((float)rr.CornerRadius.BottomLeft)),
        // No bound circle facade — RoundedCornerShape(50%) collapses
        // to a circle for square layouts and stays an ellipse for
        // non-square ones, which mirrors MAUI's Ellipse semantics.
        MauiBorderShape.Ellipse        => new RoundedCornerShape(50),
        MauiBorderShape.Rectangle      => null,
        _                              => null,
    };

    // Returns true when at least one of the five stroke-geometry knobs
    // diverges from the trivial defaults (solid stroke, butt caps,
    // miter joins, default miter limit). When false we can take the
    // fast `Modifier.border` path which uses Compose's stroke renderer.
    // Reads via IBorderStroke because the concrete MauiBorder surface
    // uses XAML-flavoured types (PenLineCap, double, ...).
    static bool HasCustomStrokeGeometry(MauiBorder border)
    {
        var stroke = (IBorderStroke)border;
        return stroke.StrokeDashPattern is { Length: >= 2 } ||
               stroke.StrokeDashOffset != 0f ||
               stroke.StrokeLineCap    != MauiLineCap.Butt ||
               stroke.StrokeLineJoin   != MauiLineJoin.Miter ||
               stroke.StrokeMiterLimit != 10f;
    }

    void ConfigureStrokeDrawCallback(MauiBorder border, float strokeThickness)
    {
        // ARGB int for native Paint — derived directly from the live
        // SolidPaint Color so the dashed path stays in sync with the
        // brush even when MapStroke doesn't refire (e.g. opacity tweak
        // bubbling through SolidPaint).
        var solidColor = (border as IStroke)?.Stroke is SolidPaint solid
            ? solid.Color
            : null;
        var stroke = (IBorderStroke)border;
        _strokeDrawCallback.StrokeArgb         = ColorMapping.ToArgb(solidColor);
        _strokeDrawCallback.StrokeThicknessDip = strokeThickness;
        _strokeDrawCallback.StrokeDashPattern  = stroke.StrokeDashPattern;
        _strokeDrawCallback.StrokeDashOffset   = stroke.StrokeDashOffset;
        _strokeDrawCallback.StrokeLineCap      = stroke.StrokeLineCap;
        _strokeDrawCallback.StrokeLineJoin     = stroke.StrokeLineJoin;
        _strokeDrawCallback.StrokeMiterLimit   = stroke.StrokeMiterLimit;
        _strokeDrawCallback.Shape              = stroke.Shape;
        var metrics = global::Android.Content.Res.Resources.System?.DisplayMetrics
            ?? throw new InvalidOperationException("Resources.System.DisplayMetrics not available.");
        _strokeDrawCallback.Density            = metrics.Density;
    }

    /// <summary>Map <see cref="MauiBorder.Stroke"/> by extracting
    /// <see cref="SolidPaint"/>.<see cref="SolidPaint.Color"/>.</summary>
    public static void MapStroke(BorderHandler handler, MauiBorder border) =>
        handler._strokeColor.Value = (border as IStroke)?.Stroke is SolidPaint solid
            ? ColorMapping.ToPackedLong(solid.Color)
            : null;

    /// <summary>Map <see cref="MauiBorder.StrokeThickness"/>.</summary>
    public static void MapStrokeThickness(BorderHandler handler, MauiBorder border) =>
        handler._strokeWidth.Value = (float)border.StrokeThickness;

    /// <summary>Bump the shape version slot.</summary>
    public static void MapShape(BorderHandler handler, MauiBorder _) =>
        handler._shapeVersion.Value++;

    /// <summary>Bump the content version slot.</summary>
    public static void MapContent(BorderHandler handler, MauiBorder _) =>
        handler._contentVersion.Value++;

    /// <summary>Bump the padding version slot.</summary>
    public static void MapPadding(BorderHandler handler, MauiBorder _) =>
        handler._paddingVersion.Value++;

    /// <summary>Map <see cref="IView.Background"/> by extracting
    /// <see cref="SolidPaint"/>.</summary>
    public static void MapBackground(BorderHandler handler, MauiBorder border) =>
        handler._backgroundColor.Value = (border as IView)?.Background is SolidPaint solid
            ? ColorMapping.ToPackedLong(solid.Color)
            : null;

    /// <summary>
    /// Bump the stroke-geometry version slot in response to
    /// <see cref="MauiBorder.StrokeDashPattern"/> changes. The actual
    /// pattern array is read live inside <see cref="BuildNode"/>.
    /// </summary>
    public static void MapStrokeDashPattern(BorderHandler handler, MauiBorder _) =>
        handler._strokeGeometryVersion.Value++;

    /// <summary>Bump the stroke-geometry version slot for
    /// <see cref="MauiBorder.StrokeDashOffset"/>.</summary>
    public static void MapStrokeDashOffset(BorderHandler handler, MauiBorder _) =>
        handler._strokeGeometryVersion.Value++;

    /// <summary>Bump the stroke-geometry version slot for
    /// <see cref="MauiBorder.StrokeLineCap"/>.</summary>
    public static void MapStrokeLineCap(BorderHandler handler, MauiBorder _) =>
        handler._strokeGeometryVersion.Value++;

    /// <summary>Bump the stroke-geometry version slot for
    /// <see cref="MauiBorder.StrokeLineJoin"/>.</summary>
    public static void MapStrokeLineJoin(BorderHandler handler, MauiBorder _) =>
        handler._strokeGeometryVersion.Value++;

    /// <summary>Bump the stroke-geometry version slot for
    /// <see cref="MauiBorder.StrokeMiterLimit"/>.</summary>
    public static void MapStrokeMiterLimit(BorderHandler handler, MauiBorder _) =>
        handler._strokeGeometryVersion.Value++;
}
