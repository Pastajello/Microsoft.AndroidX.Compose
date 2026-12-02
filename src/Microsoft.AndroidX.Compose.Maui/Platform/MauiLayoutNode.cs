using AndroidX.Compose;
using Microsoft.Maui.Handlers;
using Placeable = AndroidX.Compose.UI.Layout.Placeable;
using Rect = Microsoft.Maui.Graphics.Rect;
using Size = Microsoft.Maui.Graphics.Size;

namespace Microsoft.AndroidX.Compose.Maui.Platform;

/// <summary>
/// A Compose-backed handler whose node runs a MAUI
/// <see cref="ICrossPlatformLayout"/> (layouts, ContentView, Border).
/// </summary>
internal interface IMauiLayoutHost
{
    /// <summary>Re-run the MAUI measure / arrange on the next Compose layout pass.</summary>
    void InvalidateMauiLayout();
}

/// <summary>
/// Builds a Compose <see cref="global::AndroidX.Compose.Layout"/> whose
/// measure policy is a MAUI <see cref="ICrossPlatformLayout"/>: MAUI
/// computes the children's frames (margins, alignment, padding, spacing,
/// size requests, Grid / Flex / Absolute rules), Compose measures each child
/// once at its frame and places it there.
/// </summary>
/// <remarks>
/// During MAUI's measure the children's <see cref="Measurable"/>s are
/// published through <see cref="MauiMeasureContext"/>, so Compose-backed
/// children answer <c>GetDesiredSize</c> from Compose intrinsics (MAUI may
/// measure a child several times; Compose allows one <c>measure()</c> per
/// pass). Intrinsic queries on this node itself run MAUI's measure only.
/// </remarks>
internal static class MauiLayoutNode
{
    /// <summary>
    /// Create the node. Each child is wrapped in a
    /// <c>Box(propagateMinConstraints)</c> so there is exactly one layout
    /// node per MAUI child and the child fills the frame it is measured at.
    /// </summary>
    internal static global::AndroidX.Compose.Layout Create(
        ICrossPlatformLayout layout, IView self, IView[] children,
        MutableState<int> layoutVersion, IMauiContext context, Modifier modifier,
        Func<IView, Java.Lang.Object>? identity = null)
    {
        var state = new NodeState();
        var node = new global::AndroidX.Compose.Layout((scope, measurables, constraints) =>
            MeasureAndPlace(layout, self, children, layoutVersion, state, scope, measurables, constraints))
        {
            Modifier = modifier,
        };
        foreach (var child in children)
        {
            var composed = new Composed(c =>
            {
                var box = new Box(propagateMinConstraints: true);
                box.Add(ComposeWalker.Render(child, c, context));
                return box;
            });
            if (identity is null)
                node.Add(composed);
            else
                node.AddMovable(identity(child), composed);
        }
        return node;
    }

    /// <summary>The MAUI measure a parent requested from this node in the current pass.</summary>
    sealed class NodeState
    {
        public long Pass = -1;
        public Size Measured;
    }

    static MeasureResult MeasureAndPlace(ICrossPlatformLayout layout, IView self, IView[] children,
        MutableState<int> layoutVersion, NodeState state, MeasureScope scope, IReadOnlyList<Measurable> measurables,
        Constraints constraints)
    {
        // Snapshot read: InvalidateMeasure, padding, spacing, stroke bump
        // this and Compose re-runs the measure block.
        _ = layoutVersion.Value;

        // A parent MAUI layout asking for this node's MAUI size (see
        // MauiMeasureContext.DirectDesiredSize): take the request first so
        // nested layouts don't see it.
        var direct = scope.IsIntrinsicMeasurement ? MauiMeasureContext.TakeDirectRequest(self) : null;

        if (measurables.Count != children.Length)
        {
            if (direct is not null)
                direct.Result = Size.Zero;
            return scope.Layout(constraints.MinWidth, constraints.MinHeight, static _ => { });
        }

        using var pass = MauiMeasureContext.BeginPass();
        float density = scope.Density;
        var byView = new Dictionary<IView, Measurable>(children.Length, ReferenceEqualityComparer.Instance);
        for (int i = 0; i < children.Length; i++)
            byView[children[i]] = measurables[i];

        double widthConstraint = direct?.WidthConstraint
            ?? (constraints.HasBoundedWidth ? constraints.MaxWidth / (double)density : double.PositiveInfinity);
        double heightConstraint = direct?.HeightConstraint
            ?? (constraints.HasBoundedHeight ? constraints.MaxHeight / (double)density : double.PositiveInfinity);

        // A parent MAUI layout measured this node directly in this pass and
        // now hands it exactly that size: the children's desired sizes are
        // current, so skip straight to arrange (stock MAUI would measure
        // again with exact constraints and get the same answer).
        Size measured;
        bool exact = constraints.MinWidth == constraints.MaxWidth && constraints.MinHeight == constraints.MaxHeight;
        if (direct is null && exact && state.Pass == MauiMeasureContext.CurrentPass
            && Math.Abs(constraints.MaxWidth - state.Measured.Width * density) <= 1
            && Math.Abs(constraints.MaxHeight - state.Measured.Height * density) <= 1)
        {
            measured = state.Measured;
        }
        else
        {
            using (MauiMeasureContext.Push(byView, density))
                measured = layout.CrossPlatformMeasure(widthConstraint, heightConstraint);
        }

        if (direct is not null)
        {
            direct.Result = measured;
            state.Pass = MauiMeasureContext.CurrentPass;
            state.Measured = measured;
            return scope.Layout(0, 0, static _ => { });
        }
        state.Pass = -1;

        int width = ResolveSize(constraints.MinWidth, constraints.MaxWidth, constraints.HasBoundedWidth,
            measured.Width, self.Width, self.MinimumWidth, self.MaximumWidth, self.HorizontalLayoutAlignment, density);
        int height = ResolveSize(constraints.MinHeight, constraints.MaxHeight, constraints.HasBoundedHeight,
            measured.Height, self.Height, self.MinimumHeight, self.MaximumHeight, self.VerticalLayoutAlignment, density);

        // Intrinsic-size query: only the size matters, and arranging would
        // fire SizeChanged on the children with provisional frames.
        if (scope.IsIntrinsicMeasurement)
            return scope.Layout(width, height, static _ => { });

        using (MauiMeasureContext.Push(byView, density))
            layout.CrossPlatformArrange(new Rect(0, 0, width / (double)density, height / (double)density));

        var placed = new (Placeable Placeable, int X, int Y)?[children.Length];
        for (int i = 0; i < children.Length; i++)
        {
            var child = children[i];
            if (child.Visibility == Visibility.Collapsed)
                continue;
            var frame = child.Frame;
            if (!double.IsFinite(frame.X) || !double.IsFinite(frame.Y)
                || !double.IsFinite(frame.Width) || !double.IsFinite(frame.Height)
                || frame.Width < 0 || frame.Height < 0)
            {
                continue;
            }
            int w = (int)Math.Round(frame.Width * density);
            int h = (int)Math.Round(frame.Height * density);
            var placeable = measurables[i].Measure(Constraints.Create(w, w, h, h));
            placed[i] = (placeable, (int)Math.Round(frame.X * density), (int)Math.Round(frame.Y * density));
        }

        return scope.Layout(width, height, placement =>
        {
            foreach (var item in placed)
            {
                // MAUI frames are already mirrored for right-to-left
                // layouts: place without Compose's RTL mirroring.
                if (item is { } p)
                    placement.Place(p.Placeable, p.X, p.Y);
            }
        });
    }

    /// <summary>
    /// The node's own size (px). Exact constraints (a MAUI parent arranged
    /// this view at its frame) win. Otherwise — the view sits directly in a
    /// page, scroll view or list cell — apply what the MAUI parent would:
    /// an explicit size request, else the bounded space for Fill, else the
    /// measured size; then minimum / maximum requests.
    /// </summary>
    static int ResolveSize(int min, int max, bool bounded, double measuredDp,
        double explicitDp, double minDp, double maxDp,
        Microsoft.Maui.Primitives.LayoutAlignment alignment, float density)
    {
        if (min == max)
            return min;
        double dp = double.IsFinite(explicitDp) && explicitDp >= 0 ? explicitDp
            : bounded && alignment == Microsoft.Maui.Primitives.LayoutAlignment.Fill ? max / (double)density
            : measuredDp;
        if (double.IsFinite(maxDp) && maxDp >= 0)
            dp = Math.Min(dp, maxDp);
        if (double.IsFinite(minDp) && minDp > 0)
            dp = Math.Max(dp, minDp);
        int px = double.IsFinite(dp) ? (int)Math.Ceiling(dp * density - 0.001) : min;
        return Math.Clamp(px, min, max);
    }

    /// <summary>
    /// <c>InvalidateMeasure</c> command: re-run the MAUI layout in Compose,
    /// and request a platform layout for a handler hosted in its own
    /// <c>ComposeView</c> under a stock parent.
    /// </summary>
    internal static void MapInvalidateMeasure(IElementHandler handler, IElement view, object? args)
    {
        if (handler is IMauiLayoutHost host)
            host.InvalidateMauiLayout();
        if (handler is IViewHandler viewHandler && view is IView v)
            ViewHandler.MapInvalidateMeasure(viewHandler, v, args);
    }

    /// <summary>
    /// A child's layout-affecting property changed (options, margin, size
    /// requests, visibility): re-run its parent's MAUI layout. MAUI usually
    /// raises <c>InvalidateMeasure</c> on the parent as well; this covers
    /// children whose handlers don't.
    /// </summary>
    internal static void InvalidateParentLayout(IView child)
    {
        if (child is Microsoft.Maui.Controls.Element { Parent: Microsoft.Maui.Controls.VisualElement { Handler: IMauiLayoutHost parent } })
            parent.InvalidateMauiLayout();
    }
}
