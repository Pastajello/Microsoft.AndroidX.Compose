using System.Runtime.CompilerServices;

namespace Microsoft.AndroidX.Compose.Maui.Platform;

/// <summary>
/// Tells size-request changes apart from rendered-size changes. Controls
/// raises the <c>"Width"</c> / <c>"Height"</c> mapper keys both when
/// <c>WidthRequest</c> / <c>HeightRequest</c> change and when an arrange sets
/// the rendered <c>Width</c> / <c>Height</c>.
/// </summary>
internal static class SizeRequestTracker
{
    static readonly ConditionalWeakTable<IView, StrongBox<(double Width, double Height)>> s_last = new();

    /// <summary>
    /// <see langword="true"/> when <paramref name="view"/>'s requested size
    /// (<see cref="IView.Width"/> / <see cref="IView.Height"/>) differs from
    /// the last call (or on the first call), and records it.
    /// </summary>
    internal static bool Changed(IView view)
    {
        var current = (view.Width, view.Height);
        if (s_last.TryGetValue(view, out var last))
        {
            if (last.Value.Width.Equals(current.Width) && last.Value.Height.Equals(current.Height))
                return false;
            last.Value = current;
            return true;
        }
        s_last.AddOrUpdate(view, new StrongBox<(double, double)>(current));
        return true;
    }
}
