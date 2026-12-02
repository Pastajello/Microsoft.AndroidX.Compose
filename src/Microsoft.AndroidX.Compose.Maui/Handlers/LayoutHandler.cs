using AndroidX.Compose;
using AndroidX.Compose.Runtime;
using Microsoft.AndroidX.Compose.Maui.Platform;
using Microsoft.Maui.Handlers;
using System.Runtime.CompilerServices;
using ILayout = Microsoft.Maui.ILayout;
using MauiHorizontalStackLayout = Microsoft.Maui.Controls.HorizontalStackLayout;
using MauiVerticalStackLayout = Microsoft.Maui.Controls.VerticalStackLayout;

namespace Microsoft.AndroidX.Compose.Maui.Handlers;

/// <summary>
/// Handler for the simple stack layouts
/// (<see cref="Microsoft.Maui.Controls.VerticalStackLayout"/>,
/// <see cref="Microsoft.Maui.Controls.HorizontalStackLayout"/>) that
/// folds into the page's single <see cref="AndroidX.Compose.UI.Platform.ComposeView"/>
/// via <see cref="IComposeHandler"/>. <c>VerticalStackLayout</c> →
/// Compose <see cref="Column"/>, <c>HorizontalStackLayout</c> →
/// Compose <see cref="Row"/>.
/// </summary>
/// <remarks>
/// <para>Registered <em>only</em> for those two concrete types in
/// <see cref="Hosting.AppHostBuilderExtensions.UseAndroidXCompose"/>.
/// <c>Grid</c>, <c>AbsoluteLayout</c>, <c>FlexLayout</c>,
/// <c>StackLayout</c> stay on MAUI's stock
/// <see cref="Microsoft.Maui.Handlers.LayoutHandler"/> — their
/// measure/arrange logic lives inside
/// <c>Microsoft.Maui.Controls.Layout.CrossPlatformLayout</c> (an
/// <see cref="ILayoutManager"/>) which the stock
/// <c>LayoutViewGroup</c> drives. Children of those stock layouts
/// resolve their handlers normally; any Compose-backed leaf
/// (Label/Button/Entry/Image) returns a <c>ComposeView</c> as its
/// platform view and self-hosts when attached (one composition per
/// leaf, same as the pre-refactor behaviour).</para>
///
/// <para>Adding richer Grid / Absolute / Flex support is a follow-up
/// that needs a generic <c>Compose Layout {}</c> measure-policy
/// bridge wrapping MAUI's <see cref="ILayoutManager"/>. See
/// <c>plan.md</c>.</para>
/// </remarks>
public partial class LayoutHandler : ComposeElementHandler<ILayout>
{
    /// <summary>
    /// Property mapper. <see cref="IStackLayout.Spacing"/> +
    /// <see cref="IPadding.Padding"/> are read live during
    /// <see cref="BuildNode(IComposer)"/>; eager mapper writes go
    /// into the spacing slot so a runtime <c>Spacing</c> change
    /// triggers recomposition.
    /// </summary>
    public static IPropertyMapper<ILayout, LayoutHandler> Mapper =
        new PropertyMapper<ILayout, LayoutHandler>(ViewHandler.ViewMapper)
        {
            // Children tree changes: bumping the version slot
            // invalidates the layout's container subtree (Compose
            // smart-skips siblings whose state is unchanged).
            ["Children"]                          = MapChildren,
            ["ClipsToBounds"]                     = MapClipsToBounds,
            [nameof(IStackLayout.Spacing)]        = MapSpacing,
            [nameof(IPadding.Padding)]            = MapPadding,
        };

    /// <summary>
    /// Command mapper for MAUI's imperative layout child mutations.
    /// Each command invalidates the Compose child snapshot after MAUI
    /// has updated the live <see cref="ILayout"/>.
    /// </summary>
    public static CommandMapper<ILayout, LayoutHandler> CommandMapper =
        new(ViewCommandMapper)
        {
            ["Add"]    = MapChildMutation,
            ["Insert"] = MapChildMutation,
            ["Remove"] = MapChildMutation,
            ["Update"] = MapChildMutation,
            ["Clear"]  = MapClear,
        };

    readonly MutableState<int> _childrenVersion = new(0);
    readonly MutableState<float> _spacing = new(0f);
    readonly MutableState<bool> _clipsToBounds = new(false);
    readonly ConditionalWeakTable<IView, Java.Lang.Integer> _childIdentities = new();
    int _nextChildIdentity;
    // Thickness is a MAUI struct; not a Java type, primitive, or
    // Nullable<primitive>, so MutableState<Thickness> throws
    // NotSupportedException at construction. Use a version counter
    // and re-read VirtualView.Padding live in BuildNode (same trick
    // as _childrenVersion).
    readonly MutableState<int> _paddingVersion = new(0);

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

        return layout switch
        {
            // MAUI doesn't expose an IVerticalStackLayout / IHorizontalStackLayout
            // interface (only the concrete control types + the
            // IStackLayout interface with Spacing). We registered for
            // the two concrete VirtualView types in
            // UseAndroidXCompose, so check those.
            MauiVerticalStackLayout   => BuildStack(layout, context, vertical: true),
            MauiHorizontalStackLayout => BuildStack(layout, context, vertical: false),
            _ => throw new InvalidOperationException(
                $"Unsupported layout type '{layout.GetType().Name}'. " +
                "LayoutHandler currently only handles VerticalStackLayout / HorizontalStackLayout " +
                "— Grid/AbsoluteLayout/FlexLayout/StackLayout stay on MAUI's stock LayoutHandler. " +
                "If you're seeing this, the registration in UseAndroidXCompose claimed too much."),
        };
    }

    ComposableNode BuildStack(ILayout layout, IMauiContext context, bool vertical)
    {
        // Read live state on the composition thread so changes
        // observed via the mapper slots trigger recomposition.
        SubscribeToViewProperties();
        var spacing = _spacing.Value;
        _ = _paddingVersion.Value;  // subscribe — padding change bumps this
        var children = SnapshotChildren(layout);
        var padding = layout is IPadding pad ? pad.Padding : Thickness.Zero;

        var arrangement = spacing > 0f ? Arrangement.SpacedBy(new Dp(spacing)) : null;

        // Cross-axis alignment is per child (MAUI HorizontalOptions in a
        // vertical stack, VerticalOptions in a horizontal one): the
        // container keeps the default Start/Top and each Center/End child
        // gets ColumnScope.align / RowScope.align (see AlignInStack).
        ComposableContainer container = vertical
            ? new Column(verticalArrangement: arrangement)
            : new Row(horizontalArrangement: arrangement);

        // Build the prepended modifier in one chain:
        // 1. ApplyViewProperties wraps the OUTER box (Opacity / Scale /
        //    Rotation / Clip / Shadow / IsVisible affect the entire
        //    padded layout including its own background-painting slot).
        // 2. ClipsToBounds = true clips children to the layout's
        //    rectangle (Compose draws children outside their parent's
        //    bounds by default — this matches MAUI's Layout.IsClippedToBounds).
        // 3. Padding goes innermost so the inner content gets the
        //    inset, while alpha / clip / shadow trace the outer box.
        // PrependModifier replaces, so emit a single chained call.
        var outer = Modifier.Companion.ApplyViewProperties(layout).ApplyGestures(layout, context).ApplySemantics(layout)
            .ApplySizeRequest(layout);
        // MAUI's default HorizontalOptions=Fill stretches a stack across its
        // slot (so a background spans the row); Compose's Column/Row wrap.
        if (FillsWidth(layout))
            outer = outer.FillMaxWidth();
        if (_clipsToBounds.Value)
            outer = outer.Clip(Shape.Rectangle);
        outer = outer.ApplySolidBackground(layout);
        if (padding != Thickness.Zero)
        {
            outer = outer.Padding(
                start:  new Dp((float)padding.Left),
                top:    new Dp((float)padding.Top),
                end:    new Dp((float)padding.Right),
                bottom: new Dp((float)padding.Bottom));
        }
        container.Modifier = outer;

        for (int i = 0; i < children.Length; i++)
        {
            var child = children[i];
            container.AddMovable(
                GetChildIdentity(child),
                new Composed(c => AlignInStack(ComposeWalker.Render(child, c, context), child, vertical)));
        }

        return container;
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
    /// Bump the children-version slot so any composition reading it
    /// (the layout container) recomposes. Stock MAUI's
    /// <c>LayoutHandlerUpdate</c> command pushes the same signal
    /// through the <c>Add</c>/<c>Insert</c>/<c>Remove</c>/
    /// <c>Update</c>/<c>Clear</c> command mapper entries above.
    /// The property mapping remains as a compatibility path for
    /// callers that explicitly update <c>Children</c>.
    /// </summary>
    public static void MapChildren(LayoutHandler handler, ILayout layout)
    {
        handler._childrenVersion.Value++;
    }

    /// <summary>
    /// Map <see cref="ILayout.ClipsToBounds"/> to a
    /// <c>Modifier.Clip(RectangleShape)</c> on the outer container.
    /// When <see langword="true"/>, children that overflow the
    /// layout's measured bounds are clipped — matches MAUI's
    /// <c>Layout.IsClippedToBounds</c> contract.
    /// </summary>
    public static void MapClipsToBounds(LayoutHandler handler, ILayout layout) =>
        handler._clipsToBounds.Value = layout.ClipsToBounds;

    /// <summary>Map <see cref="IStackLayout.Spacing"/> to the spacing slot (dp).</summary>
    public static void MapSpacing(LayoutHandler handler, ILayout layout)
    {
        if (layout is IStackLayout stack)
            handler._spacing.Value = (float)stack.Spacing;
    }

    /// <summary>
    /// Bump the padding-version slot so any composition reading
    /// <see cref="IPadding.Padding"/> on the live <c>VirtualView</c>
    /// recomposes. Wraps silently around <see cref="int.MaxValue"/>;
    /// the only thing Compose checks is value-not-equal-to-previous.
    /// </summary>
    public static void MapPadding(LayoutHandler handler, ILayout layout)
    {
        handler._paddingVersion.Value++;
    }

    /// <summary>
    /// Cross-axis alignment of one stack child: <c>HorizontalOptions</c>
    /// in a vertical stack, <c>VerticalOptions</c> in a horizontal one.
    /// <see langword="null"/> means the container default (Start / Top),
    /// which is also how <c>Fill</c> renders for children that don't
    /// fill the cross axis themselves.
    /// </summary>
    internal static object? CrossAxisAlignment(IView child, bool vertical)
    {
        var align = vertical ? child.HorizontalLayoutAlignment : child.VerticalLayoutAlignment;
        return (align, vertical) switch
        {
            (Microsoft.Maui.Primitives.LayoutAlignment.Center, true)  => Alignment.Horizontal.CenterHorizontally,
            (Microsoft.Maui.Primitives.LayoutAlignment.End,    true)  => Alignment.Horizontal.End,
            (Microsoft.Maui.Primitives.LayoutAlignment.Center, false) => Alignment.Vertical.CenterVertically,
            (Microsoft.Maui.Primitives.LayoutAlignment.End,    false) => Alignment.Vertical.Bottom,
            _ => null,
        };
    }

    // Wrap instead of mutating the child's node: handlers may hand back a
    // node they keep. The wrapper Box sizes to the child, so the align
    // modifier (evaluated in the Column/Row scope) positions it.
    static ComposableNode AlignInStack(ComposableNode node, IView child, bool vertical)
    {
        var modifier = CrossAxisAlignment(child, vertical) switch
        {
            Alignment.Horizontal h => Modifier.Companion.Align(h),
            Alignment.Vertical v   => Modifier.Companion.Align(v),
            _ => null,
        };
        if (modifier is null)
            return node;
        var box = new Box { Modifier = modifier };
        box.Add(node);
        return box;
    }

    static bool FillsWidth(ILayout layout) =>
        layout.HorizontalLayoutAlignment == Microsoft.Maui.Primitives.LayoutAlignment.Fill
        && layout is not Microsoft.Maui.Controls.VisualElement { WidthRequest: >= 0d }
        && layout is not Microsoft.Maui.Controls.Element { Parent: Microsoft.Maui.Controls.HorizontalStackLayout };

    /// <summary>
    /// A child's <c>HorizontalOptions</c> / <c>VerticalOptions</c> changed:
    /// recompose the Compose-backed parent (stack or Border) so its align modifier follows.
    /// </summary>
    internal static void InvalidateChildAlignment(IView child)
    {
        if (child is not Microsoft.Maui.Controls.Element { Parent: Microsoft.Maui.Controls.VisualElement { Handler: { } handler } })
            return;
        if (handler is LayoutHandler parent)
            parent._childrenVersion.Value++;
        else if (handler is IComposeHandler compose)
            compose.BumpViewPropertiesVersion();   // e.g. Border aligning its content
    }
}
