using AndroidX.Compose;
using Layout = AndroidX.Compose.Layout;

namespace Microsoft.AndroidX.Compose.Maui.Platform;

/// <summary>
/// Wraps Compose content whose intrinsic sizes are wrong, so a MAUI layout
/// (which sizes Compose children from intrinsics, see
/// <see cref="MauiMeasureContext"/>) gives it its real size. Material3's
/// <c>FloatingActionButtonMenu</c> has no intrinsic overrides, and its
/// default intrinsics report a height of about 32767 px at any width.
/// </summary>
/// <remarks>
/// The wrapper measures the content for real with an unbounded height and
/// keeps that size in snapshot state. Intrinsic queries answer from that
/// state and don't touch the content; reading the state ties the parent's
/// measure to it, so a new size re-runs the parent's layout on the next
/// frame. Before the first measure the size is zero. Only for content whose
/// height doesn't depend on the width it gets.
/// </remarks>
internal static class MeasuredIntrinsics
{
    /// <summary>The last measured size; one instance per view, kept across recompositions.</summary>
    internal sealed class Cache
    {
        internal readonly MutableState<int> Width = new(0);
        internal readonly MutableState<int> Height = new(0);
    }

    internal static Layout Wrap(ComposableNode content, Cache cache)
    {
        var layout = new Layout((scope, measurables, constraints) =>
        {
            if (measurables.Count == 0 || scope.IsIntrinsicMeasurement)
                return scope.Layout(cache.Width.Value, cache.Height.Value, static _ => { });

            var placeable = measurables[0].Measure(Constraints.Create(0, constraints.MaxWidth, 0, int.MaxValue));
            cache.Width.Value = placeable.Width;
            cache.Height.Value = placeable.Height;
            return scope.Layout(
                Math.Clamp(placeable.Width, constraints.MinWidth, constraints.MaxWidth),
                Math.Clamp(placeable.Height, constraints.MinHeight, constraints.MaxHeight),
                placement => placement.Place(placeable, 0, 0));
        });
        layout.Add(content);
        return layout;
    }
}
