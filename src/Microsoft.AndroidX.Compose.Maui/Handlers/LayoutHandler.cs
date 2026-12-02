using AndroidX.Compose;
using AndroidX.Compose.Runtime;
using Microsoft.AndroidX.Compose.Maui.Platform;
using Microsoft.Maui.Handlers;
using System.Runtime.CompilerServices;
using ILayout = Microsoft.Maui.ILayout;

namespace Microsoft.AndroidX.Compose.Maui.Handlers;

/// <summary>
/// Handler for every MAUI <see cref="Microsoft.Maui.Controls.Layout"/>
/// (<c>Grid</c>, <c>VerticalStackLayout</c>, <c>HorizontalStackLayout</c>,
/// <c>StackLayout</c>, <c>AbsoluteLayout</c>, <c>FlexLayout</c> and custom
/// layouts) that folds into the page's single
/// <see cref="AndroidX.Compose.UI.Platform.ComposeView"/>.
/// </summary>
/// <remarks>
/// <para><b>MAUI computes the layout, Compose renders it.</b> The layout
/// becomes one Compose <see cref="global::AndroidX.Compose.Layout"/> whose measure
/// policy runs the layout's own MAUI <see cref="ILayoutManager"/>
/// (<c>CrossPlatformMeasure</c> / <c>CrossPlatformArrange</c>). Margins,
/// alignment (including MAUI's "fixed size + Fill = centered"), padding,
/// spacing, minimum / maximum / explicit sizes, collapsed children, Grid
/// rows and columns, Flex and Absolute rules therefore behave exactly like
/// the stock backend, because they are the stock code.</para>
///
/// <para><b>Measuring children.</b> MAUI's managers call
/// <c>child.Measure(w, h)</c>, sometimes repeatedly; Compose allows one
/// <c>measure()</c> per child per pass. During the MAUI measure the
/// children's Compose <see cref="Measurable"/>s are published in
/// <see cref="MauiMeasureContext"/> and Compose-backed children answer
/// <c>GetDesiredSize</c> from intrinsics. After MAUI's arrange, each child is
/// measured once at exactly its <see cref="IView.Frame"/> and placed there.
/// Stock (non-Compose) children are measured by their own handlers as usual
/// and hosted through <c>AndroidView</c>.</para>
///
/// <para><b>Invalidation.</b> The measure policy reads a version state, so
/// MAUI's <c>InvalidateMeasure</c> (raised when a child's margin, options,
/// size requests or Grid position change) and layout property mappers make
/// Compose re-measure. Compose children that change size invalidate the
/// layout on their own.</para>
/// </remarks>
public partial class LayoutHandler : ComposeElementHandler<ILayout>, IMauiLayoutHost
{
    /// <summary>
    /// Property mapper. Spacing and padding are read by the MAUI layout
    /// manager during measure; their mappers only request a re-measure.
    /// </summary>
    public static IPropertyMapper<ILayout, LayoutHandler> Mapper =
        new PropertyMapper<ILayout, LayoutHandler>(ViewHandler.ViewMapper)
        {
            // Children tree changes: bumping the version slot recomposes
            // the layout's children (Compose smart-skips unchanged ones).
            ["Children"]                          = MapChildren,
            ["ClipsToBounds"]                     = MapClipsToBounds,
            [nameof(IStackLayout.Spacing)]        = MapSpacing,
            [nameof(IPadding.Padding)]            = MapPadding,
        };

    /// <summary>
    /// Command mapper: MAUI's imperative child mutations recompose the
    /// children; <c>InvalidateMeasure</c> re-runs the MAUI layout.
    /// </summary>
    public static CommandMapper<ILayout, LayoutHandler> CommandMapper =
        new(ViewCommandMapper)
        {
            ["Add"]    = MapChildMutation,
            ["Insert"] = MapChildMutation,
            ["Remove"] = MapChildMutation,
            ["Update"] = MapChildMutation,
            ["Clear"]  = MapClear,
            [nameof(IView.InvalidateMeasure)] = MauiLayoutNode.MapInvalidateMeasure,
        };

    readonly MutableState<int> _childrenVersion = new(0);
    readonly MutableState<int> _layoutVersion = new(0);
    readonly MutableState<bool> _clipsToBounds = new(false);
    readonly ConditionalWeakTable<IView, Java.Lang.Integer> _childIdentities = new();
    int _nextChildIdentity;

    /// <summary>Construct a handler with the default mappers.</summary>
    public LayoutHandler() : base(Mapper, CommandMapper) { }

    /// <summary>Construct a handler with custom mappers.</summary>
    public LayoutHandler(IPropertyMapper? mapper, CommandMapper? commandMapper = null)
        : base(mapper ?? Mapper, commandMapper ?? CommandMapper) { }

    /// <inheritdoc/>
    public override ComposableNode BuildNode(IComposer composer)
    {
        var layout = VirtualView
            ?? throw new InvalidOperationException("VirtualView not set on LayoutHandler.");
        var context = MauiContext
            ?? throw new InvalidOperationException("MauiContext not set on LayoutHandler.");

        SubscribeToViewProperties();
        var children = SnapshotChildren(layout);

        // View properties (opacity, transforms, visibility, shadow) on the
        // whole box, then the optional clip, then the background over the
        // full laid-out size. Padding and size requests are part of the MAUI
        // layout computation, not modifiers.
        var modifier = Modifier.Companion.ApplyViewProperties(layout).ApplyGestures(layout, context).ApplySemantics(layout);
        if (_clipsToBounds.Value)
            modifier = modifier.Clip(Shape.Rectangle);
        modifier = modifier.ApplySolidBackground(layout);

        return MauiLayoutNode.Create(layout, layout, children, _layoutVersion, context, modifier, child => GetChildIdentity(child));
    }

    internal IView[] SnapshotChildren(ILayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        _ = _childrenVersion.Value;
        var children = new IView[layout.Count];
        for (int i = 0; i < children.Length; i++)
            children[i] = layout[i];
        return children;
    }

    internal int ChildrenVersion => _childrenVersion.Value;

    internal Java.Lang.Object ChildrenVersionState => (Java.Lang.Object)_childrenVersion._state;

    internal Java.Lang.Integer GetChildIdentity(IView child)
    {
        ArgumentNullException.ThrowIfNull(child);
        return _childIdentities.GetValue(child, CreateChildIdentity);
    }

    Java.Lang.Integer CreateChildIdentity(IView _)
    {
        if (_nextChildIdentity == int.MaxValue)
            throw new InvalidOperationException("LayoutHandler exhausted its deterministic child identities.");
        return Java.Lang.Integer.ValueOf(_nextChildIdentity++)
            ?? throw new InvalidOperationException("Unable to box a LayoutHandler child identity.");
    }

    static void MapChildMutation(LayoutHandler handler, ILayout layout, object? args)
    {
        if (args is LayoutHandlerUpdate)
            MapChildren(handler, layout);
    }

    static void MapClear(LayoutHandler handler, ILayout layout, object? args) =>
        MapChildren(handler, layout);

    /// <summary>
    /// Bump the children-version slot so the layout recomposes its
    /// children. Stock MAUI's <c>LayoutHandlerUpdate</c> command pushes the
    /// same signal through the <c>Add</c>/<c>Insert</c>/<c>Remove</c>/
    /// <c>Update</c>/<c>Clear</c> command mapper entries above.
    /// </summary>
    public static void MapChildren(LayoutHandler handler, ILayout layout)
    {
        ArgumentNullException.ThrowIfNull(handler);
        handler._childrenVersion.Value++;
        handler._layoutVersion.Value++;
    }

    /// <summary>
    /// Map <see cref="ILayout.ClipsToBounds"/> to a
    /// <c>Modifier.Clip(RectangleShape)</c> on the layout, matching MAUI's
    /// <c>Layout.IsClippedToBounds</c>.
    /// </summary>
    public static void MapClipsToBounds(LayoutHandler handler, ILayout layout)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(layout);
        handler._clipsToBounds.Value = layout.ClipsToBounds;
    }

    /// <summary>Spacing is read by the MAUI layout manager; request a re-measure.</summary>
    public static void MapSpacing(LayoutHandler handler, ILayout layout)
    {
        ArgumentNullException.ThrowIfNull(handler);
        handler._layoutVersion.Value++;
    }

    /// <summary>Padding is read by the MAUI layout manager; request a re-measure.</summary>
    public static void MapPadding(LayoutHandler handler, ILayout layout)
    {
        ArgumentNullException.ThrowIfNull(handler);
        handler._layoutVersion.Value++;
    }

    void IMauiLayoutHost.InvalidateMauiLayout() => _layoutVersion.Value++;
}
