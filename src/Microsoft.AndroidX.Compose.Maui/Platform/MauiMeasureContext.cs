using Size = Microsoft.Maui.Graphics.Size;
using AndroidX.Compose;

namespace Microsoft.AndroidX.Compose.Maui.Platform;

/// <summary>
/// Bridges MAUI's measure protocol to Compose while a MAUI
/// <see cref="ICrossPlatformLayout"/> runs inside a Compose <c>Layout</c>
/// (<see cref="MauiLayoutNode"/>). MAUI's layout managers call
/// <c>child.Measure(w, h)</c>, possibly several times per pass; Compose allows
/// one <c>measure()</c> per child per pass. While a layout is measuring, its
/// children's <see cref="Measurable"/>s are published here and
/// <see cref="ComposeElementHandler{TVirtualView}.GetDesiredSize"/> answers
/// without measuring:
/// <list type="bullet">
///   <item><description>a leaf from Compose intrinsics, which can be queried
///     repeatedly;</description></item>
///   <item><description>a nested MAUI layout by running its MAUI measure
///     directly with the real constraints (one intrinsic round trip carries
///     the request, see <see cref="DirectDesiredSize"/>).</description></item>
/// </list>
/// The real <c>measure()</c> happens once per child after MAUI's arrange, at
/// the child's final frame. Results are cached per child and constraints for
/// the duration of the outermost layout pass.
/// </summary>
internal static class MauiMeasureContext
{
    sealed class Frame(Dictionary<IView, Measurable> children, float density, Frame? parent)
    {
        public Dictionary<IView, Measurable> Children { get; } = children;
        public float Density { get; } = density;
        public Frame? Parent { get; } = parent;
    }

    /// <summary>A pending direct-measure request for a nested MAUI layout.</summary>
    internal sealed class DirectRequest(IView target, double widthConstraint, double heightConstraint)
    {
        public IView Target { get; } = target;
        public double WidthConstraint { get; } = widthConstraint;
        public double HeightConstraint { get; } = heightConstraint;
        public Size? Result { get; set; }
    }

    readonly record struct CacheKey(IView View, double WidthConstraint, double HeightConstraint);

    sealed class ReferenceKeyComparer : IEqualityComparer<CacheKey>
    {
        public static readonly ReferenceKeyComparer Instance = new();
        public bool Equals(CacheKey x, CacheKey y) =>
            ReferenceEquals(x.View, y.View)
            && x.WidthConstraint.Equals(y.WidthConstraint)
            && x.HeightConstraint.Equals(y.HeightConstraint);
        public int GetHashCode(CacheKey key) =>
            HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.View),
                key.WidthConstraint, key.HeightConstraint);
    }

    // A nested layout measured through intrinsics pushes its own frame while
    // the parent's MAUI measure is running; frames form a stack per thread.
    [ThreadStatic] static Frame? t_top;
    [ThreadStatic] static DirectRequest? t_direct;
    // Desired sizes for the outermost layout pass on this thread. Content
    // can't change during a layout pass (composition is done), so a child
    // measured again with the same constraints — by a nested layout's direct
    // measure and then by its real measure — gets the same answer.
    [ThreadStatic] static Dictionary<CacheKey, Size>? t_cache;
    [ThreadStatic] static int t_passDepth;
    [ThreadStatic] static long t_pass;

    /// <summary>Identifier of the outermost layout pass running on this thread.</summary>
    internal static long CurrentPass => t_pass;

    /// <summary>
    /// Open (or join) a layout pass; the desired-size cache lives until the
    /// outermost pass ends.
    /// </summary>
    internal static PassScope BeginPass()
    {
        if (t_passDepth++ == 0)
        {
            t_pass++;
            (t_cache ??= new(ReferenceKeyComparer.Instance)).Clear();
        }
        return new PassScope();
    }

    /// <summary>Ends the pass opened by <see cref="BeginPass"/>.</summary>
    internal readonly struct PassScope : IDisposable
    {
        public void Dispose()
        {
            if (--t_passDepth == 0)
                t_cache?.Clear();
        }
    }

    /// <summary>Publish <paramref name="children"/> for the duration of the returned scope.</summary>
    internal static Scope Push(Dictionary<IView, Measurable> children, float density)
    {
        t_top = new Frame(children, density, t_top);
        return new Scope();
    }

    /// <summary>Pops the frame pushed by <see cref="Push"/>.</summary>
    internal readonly struct Scope : IDisposable
    {
        public void Dispose() => t_top = t_top?.Parent;
    }

    /// <summary>The measurable of <paramref name="view"/> in the innermost measuring layout.</summary>
    internal static bool TryGet(IView view, out Measurable measurable, out float density)
    {
        if (t_top is { } top && top.Children.TryGetValue(view, out var found))
        {
            measurable = found;
            density = top.Density;
            return true;
        }
        measurable = null!;
        density = 0;
        return false;
    }

    /// <summary>
    /// Called at the start of a MAUI layout node's intrinsic measure: the
    /// direct-measure request addressed to <paramref name="self"/>, if any.
    /// The request is consumed so nested layouts don't see it.
    /// </summary>
    internal static DirectRequest? TakeDirectRequest(IView self)
    {
        if (t_direct is { } request && ReferenceEquals(request.Target, self))
        {
            t_direct = null;
            return request;
        }
        return null;
    }

    /// <summary>
    /// MAUI desired size of a child that is itself a MAUI layout node: its
    /// <c>CrossPlatformMeasure</c> under the real MAUI constraints. Compose
    /// intrinsics can't carry a width constraint together with a height one,
    /// and each intrinsic query would re-run the nested MAUI measure (twice
    /// per level, so exponential in nesting depth). Instead one intrinsic
    /// query carries the request; the nested node measures with the request's
    /// constraints and reports the MAUI size.
    /// </summary>
    internal static Size DirectDesiredSize(IView view, Measurable measurable, float density,
        double widthConstraint, double heightConstraint, ref bool intrinsicsUnsupported)
    {
        // Like the stock handlers' GetDesiredSizeFromHandler: an explicit size
        // replaces the constraint, then minimum / maximum bound it.
        widthConstraint = Constrain(widthConstraint, view.Width, view.MinimumWidth, view.MaximumWidth);
        heightConstraint = Constrain(heightConstraint, view.Height, view.MinimumHeight, view.MaximumHeight);
        var key = new CacheKey(view, widthConstraint, heightConstraint);
        if (t_cache is { } cache && cache.TryGetValue(key, out var cached))
            return cached;

        var request = new DirectRequest(view, widthConstraint, heightConstraint);
        var previous = t_direct;
        t_direct = request;
        try
        {
            measurable.MaxIntrinsicWidth(ToPx(heightConstraint, density));
        }
        finally
        {
            t_direct = previous;
        }

        // Not answered (the node is wrapped in something that doesn't forward
        // intrinsics): measure through plain intrinsics.
        if (request.Result is not { } measured)
            return DesiredSize(view, measurable, density, widthConstraint, heightConstraint, ref intrinsicsUnsupported);

        var size = Resolve(view, measured.Width, measured.Height, widthConstraint, heightConstraint);
        if (t_cache is { } c)
            c[key] = size;
        return size;
    }

    /// <summary>
    /// MAUI desired size (dp, without margins — MAUI adds them) of a child
    /// whose content is <paramref name="measurable"/>, under MAUI constraints
    /// <paramref name="widthConstraint"/> × <paramref name="heightConstraint"/>
    /// (dp, may be infinite). Honors explicit, minimum and maximum size
    /// requests like the stock handlers' GetDesiredSize.
    /// </summary>
    internal static Size DesiredSize(IView view, Measurable measurable, float density,
        double widthConstraint, double heightConstraint, ref bool intrinsicsUnsupported)
    {
        // Like the stock handlers' GetDesiredSizeFromHandler: an explicit size
        // replaces the constraint, then minimum / maximum bound it.
        widthConstraint = Constrain(widthConstraint, view.Width, view.MinimumWidth, view.MaximumWidth);
        heightConstraint = Constrain(heightConstraint, view.Height, view.MinimumHeight, view.MaximumHeight);
        var key = new CacheKey(view, widthConstraint, heightConstraint);
        if (t_cache is { } cache && cache.TryGetValue(key, out var cached))
            return cached;

        // Unset size requests are NaN (explicit, minimum) or infinity (maximum).
        double explicitWidth = view.Width, explicitHeight = view.Height;
        double maxWidth = Math.Min(widthConstraint, Maximum(view.MaximumWidth));
        double maxHeight = Math.Min(heightConstraint, Maximum(view.MaximumHeight));

        Size size;
        if (!intrinsicsUnsupported)
        {
            try
            {
                double width = explicitWidth, height = explicitHeight;
                if (!(explicitWidth >= 0 && explicitHeight >= 0))
                {
                    // Width (intrinsic at the height, or explicit), then the
                    // height at that width: one JNI call.
                    var (w, h) = measurable.MaxIntrinsicSize(
                        ToPx(explicitHeight >= 0 ? explicitHeight : maxHeight, density),
                        explicitWidth >= 0 ? ToPx(explicitWidth, density) : -1,
                        ToPx(Minimum(view.MinimumWidth), density),
                        ToPx(maxWidth, density));
                    if (!(explicitWidth >= 0))
                        width = ToDp(w, density);
                    if (!(explicitHeight >= 0))
                        height = ToDp(h, density);
                    WarnIfImplausible(view, w, h);
                }
                size = Resolve(view, width, height, widthConstraint, heightConstraint);
                if (t_cache is { } c)
                    c[key] = size;
                return size;
            }
            catch (Java.Lang.Throwable)
            {
                // SubcomposeLayout-based content (LazyColumn, pagers, ...) does
                // not support intrinsics. Remember and fall back below.
                intrinsicsUnsupported = true;
            }
        }

        // No intrinsic size: take the available space (what a stock lazy list
        // does in a bounded slot); unbounded axes collapse to the minimum.
        return Resolve(view,
            double.IsFinite(maxWidth) ? maxWidth : 0,
            double.IsFinite(maxHeight) ? maxHeight : 0,
            widthConstraint, heightConstraint);
    }

    // Compose packs constraints into 64 bits; an unbounded axis measured
    // through default intrinsics can come back as one of its caps (32767 px
    // and up) instead of a real size. MAUI would make that the frame.
    const int ImplausibleIntrinsicPx = 32767;
    static readonly HashSet<Type> s_warnedImplausible = [];

    static void WarnIfImplausible(IView view, int widthPx, int heightPx)
    {
        if ((heightPx < ImplausibleIntrinsicPx || heightPx >= int.MaxValue - 1)
            && (widthPx < ImplausibleIntrinsicPx || widthPx >= int.MaxValue - 1))
        {
            return;
        }
        lock (s_warnedImplausible)
        {
            if (!s_warnedImplausible.Add(view.GetType()))
                return;
        }
        global::Android.Util.Log.Warn("Compose.Maui",
            $"{view.GetType().Name}: Compose intrinsic size {widthPx}x{heightPx} px looks bogus; " +
            "the MAUI layout will use it as the frame. Wrap the content in MeasuredIntrinsics.");
    }

    /// <summary>
    /// Apply explicit, maximum and minimum size requests to a measured size,
    /// in the order of MAUI's <c>LayoutExtensions.ResolveConstraints</c>
    /// (explicit replaces measured, then maximum, then minimum wins).
    /// </summary>
    static Size Resolve(IView view, double width, double height, double widthConstraint, double heightConstraint) =>
        new(ResolveLength(width, view.Width, view.MinimumWidth, view.MaximumWidth, widthConstraint),
            ResolveLength(height, view.Height, view.MinimumHeight, view.MaximumHeight, heightConstraint));

    static double ResolveLength(double measured, double explicitLength, double min, double max, double constraint)
    {
        double length = explicitLength >= 0 ? explicitLength : Math.Min(measured, constraint);
        length = Math.Min(length, Maximum(max));
        length = Math.Max(length, Minimum(min));
        return double.IsFinite(length) ? length : 0;
    }

    static double Constrain(double constraint, double explicitLength, double min, double max)
    {
        if (explicitLength >= 0)
            constraint = explicitLength;
        return Math.Max(Minimum(min), Math.Min(constraint, Maximum(max)));
    }

    static double Minimum(double value) => double.IsFinite(value) && value > 0 ? value : 0;

    static double Maximum(double value) => double.IsNaN(value) || value < 0 ? double.PositiveInfinity : value;

    /// <summary>dp → px for an intrinsic query or constraint; infinity → unbounded.</summary>
    internal static int ToPx(double dp, float density) =>
        !double.IsFinite(dp) ? int.MaxValue
        : dp <= 0 ? 0
        : (int)Math.Min(int.MaxValue - 1, Math.Ceiling(dp * density - 0.001));

    /// <summary>px → dp; Compose's unbounded marker → infinity.</summary>
    internal static double ToDp(int px, float density) =>
        px >= int.MaxValue - 1 ? double.PositiveInfinity : px / (double)density;
}
