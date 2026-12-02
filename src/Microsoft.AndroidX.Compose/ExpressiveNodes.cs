using Android.Runtime;
using AndroidX.Compose.Material3;
using AndroidX.Compose.Runtime;
using AndroidX.Compose.UI.Graphics.Vector;

namespace AndroidX.Compose;

// Internal Material 3 Expressive nodes (Material3 1.5.0) used by the MAUI
// backend. They wrap the bridges in ExpressiveBridges.cs. All underlying
// composables are @ExperimentalMaterial3ExpressiveApi.

/// <summary>Determinate Material 3 Expressive wavy linear progress indicator.</summary>
internal sealed class WavyLinearProgressIndicator : ComposableNode
{
    FloatFunction0? _progress;

    /// <summary>Progress in [0, 1].</summary>
    public float Progress { get; set; }

    /// <summary>Active indicator color; <see langword="null"/> uses the M3 default.</summary>
    public Color? Color { get; set; }

    public override void Render(IComposer composer)
    {
        var progress = _progress ??= new FloatFunction0(() => Progress);
        ComposeBridges.LinearWavyProgressIndicator(progress, BuildModifier(), Color, composer);
    }
}

/// <summary>
/// Material 3 Expressive loading indicator in any of its four forms:
/// indeterminate or determinate (<see cref="Progress"/>), plain or drawn on
/// a filled container (<see cref="Contained"/>).
/// </summary>
internal sealed class ExpressiveLoadingIndicator : ComposableNode
{
    FloatFunction0? _progress;

    /// <summary>Progress in [0, 1]; <see langword="null"/> for indeterminate.</summary>
    public float? Progress { get; set; }

    public bool Contained { get; set; }

    /// <summary>Indicator color; <see langword="null"/> uses the M3 default.</summary>
    public Color? Color { get; set; }

    public override void Render(IComposer composer)
    {
        var modifier = BuildModifier();
        if (Progress is null)
        {
            if (Contained)
                ComposeBridges.ContainedLoadingIndicator(modifier, Color, composer);
            else
                ComposeBridges.LoadingIndicator(modifier, Color, composer);
            return;
        }
        var progress = _progress ??= new FloatFunction0(() => Progress ?? 0f);
        if (Contained)
            ComposeBridges.ContainedLoadingIndicatorDeterminate(progress, modifier, Color, composer);
        else
            ComposeBridges.LoadingIndicatorDeterminate(progress, modifier, Color, composer);
    }
}

/// <summary>
/// Material 3 Expressive wavy progress indicator: linear or circular,
/// determinate (<see cref="Progress"/>) or indeterminate.
/// </summary>
internal sealed class ExpressiveWavyProgress : ComposableNode
{
    FloatFunction0? _progress;

    /// <summary>Progress in [0, 1]; <see langword="null"/> for indeterminate.</summary>
    public float? Progress { get; set; }

    public bool Circular { get; set; }

    /// <summary>Active indicator color; <see langword="null"/> uses the M3 default.</summary>
    public Color? Color { get; set; }

    public override void Render(IComposer composer)
    {
        var modifier = BuildModifier();
        if (Progress is null)
        {
            if (Circular)
                ComposeBridges.CircularWavyProgressIndicatorIndeterminate(modifier, Color, composer);
            else
                ComposeBridges.LinearWavyProgressIndicatorIndeterminate(modifier, Color, composer);
            return;
        }
        var progress = _progress ??= new FloatFunction0(() => Progress ?? 0f);
        if (Circular)
            ComposeBridges.CircularWavyProgressIndicator(progress, modifier, Color, composer);
        else
            ComposeBridges.LinearWavyProgressIndicator(progress, modifier, Color, composer);
    }
}

/// <summary>
/// Material 3 Expressive button whose shape morphs while pressed
/// (<c>Button(onClick, shapes = ButtonDefaults.shapes(...))</c>).
/// </summary>
internal sealed class ShapeMorphButton : ComposableContainer
{
    readonly Action _onClick;

    public ShapeMorphButton(Action onClick) => _onClick = onClick;

    /// <summary>Resting shape; <see langword="null"/> uses the M3 default. The pressed shape is always the M3 default.</summary>
    public Shape? Shape { get; set; }

    public ButtonColors? Colors { get; set; }

    public PaddingValues? ContentPadding { get; set; }

    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Expressive size (container height in dp: 32, 40, 56, 96, 136). When
    /// set, the resting and pressed shapes are scaled for that height and
    /// <see cref="Shape"/> is ignored.
    /// </summary>
    public float? ContainerHeight { get; set; }

    public override void Render(IComposer composer)
    {
        var modifier = BuildModifier();
        var shapes = ContainerHeight is { } height
            ? ComposeBridges.ButtonDefaultsShapesForJvm(height, composer)
            : ComposeBridges.ButtonDefaultsShapesJvm(Shape, composer);
        try
        {
            var content = ComposableLambdas.Wrap3(composer, c => RenderChildren(c));
            ComposeBridges.ButtonWithShapes(new ComposableLambda0(_onClick), shapes, modifier,
                Enabled, Colors, ContentPadding, content, composer);
        }
        finally
        {
            JNIEnv.DeleteLocalRef(shapes);
        }
    }
}

/// <summary>Position of a button inside a connected button group.</summary>
internal enum ConnectedButtonPosition
{
    Leading,
    Middle,
    Trailing,
}

/// <summary>
/// Toggle button styled for a Material 3 Expressive connected button group:
/// the outer corners are rounded, and the shape morphs when pressed or checked.
/// </summary>
internal sealed class ConnectedToggleButton : ComposableContainer
{
    readonly Action<bool> _onCheckedChange;

    public ConnectedToggleButton(bool @checked, Action<bool> onCheckedChange, ConnectedButtonPosition position)
    {
        Checked = @checked;
        _onCheckedChange = onCheckedChange;
        Position = position;
    }

    public bool Checked { get; }

    public ConnectedButtonPosition Position { get; }

    public bool Enabled { get; set; } = true;

    public override void Render(IComposer composer)
    {
        var shapes = Position switch
        {
            ConnectedButtonPosition.Leading  => ComposeBridges.ConnectedLeadingButtonShapesJvm(composer),
            ConnectedButtonPosition.Trailing => ComposeBridges.ConnectedTrailingButtonShapesJvm(composer),
            _                                => ComposeBridges.ConnectedMiddleButtonShapesJvm(composer),
        };
        try
        {
            var onCheckedChange = new ComposableLambda1(value =>
                _onCheckedChange(value is Java.Lang.Boolean b && b.BooleanValue()));
            var content = ComposableLambdas.Wrap3(composer, c => RenderChildren(c));
            ComposeBridges.ToggleButton(Checked, onCheckedChange, BuildModifier(), Enabled,
                shapes, content, composer);
        }
        finally
        {
            JNIEnv.DeleteLocalRef(shapes);
        }
    }
}

/// <summary>
/// Material 3 Expressive split button: a leading action button and a
/// trailing toggle (typically opening a menu) laid out as one control.
/// </summary>
internal sealed class SplitButtonNode : ComposableNode
{
    public required string Text { get; init; }

    public required Action OnClick { get; init; }

    /// <summary>Whether the trailing toggle is checked (its menu is open).</summary>
    public bool Checked { get; init; }

    public required Action<bool> OnCheckedChange { get; init; }

    public bool Enabled { get; init; } = true;

    public override void Render(IComposer composer)
    {
        var leading = ComposableLambdas.Wrap2(composer, c =>
            ComposeBridges.SplitLeadingButton(
                new ComposableLambda0(OnClick), null, Enabled,
                ComposableLambdas.Wrap3(c, inner => new Text(Text).Render(inner)), c));

        var trailing = ComposableLambdas.Wrap2(composer, c =>
            ComposeBridges.SplitTrailingButton(
                Checked,
                new ComposableLambda1(value => OnCheckedChange(value is Java.Lang.Boolean b && b.BooleanValue())),
                null, Enabled,
                ComposableLambdas.Wrap3(c, inner =>
                    new Icon(Checked ? Icons.Filled.KeyboardArrowUp : Icons.Filled.KeyboardArrowDown, "More options")
                        .Render(inner)),
                c));

        ComposeBridges.SplitButtonLayout(leading, trailing, BuildModifier(), composer);
    }
}

/// <summary>Material 3 Expressive horizontal floating toolbar; children are its items.</summary>
internal sealed class FloatingToolbarNode : ComposableContainer
{
    public bool Expanded { get; set; } = true;

    public override void Render(IComposer composer)
    {
        var content = ComposableLambdas.Wrap3(composer, c => RenderChildren(c));
        ComposeBridges.HorizontalFloatingToolbar(Expanded, BuildModifier(), content, composer);
    }
}

/// <summary>
/// Material 3 Expressive floating action button menu: a toggle FAB that
/// morphs into a close button and reveals labelled items above it.
/// </summary>
internal sealed class FabMenuNode : ComposableNode
{
    public bool Expanded { get; init; }

    public required Action<bool> OnExpandedChange { get; init; }

    public required IReadOnlyList<(ImageVector Icon, string Label)> Items { get; init; }

    public required Action<int> OnItemClick { get; init; }

    public override void Render(IComposer composer)
    {
        var button = ComposableLambdas.Wrap2(composer, c =>
            ComposeBridges.ToggleFloatingActionButton(
                Expanded,
                new ComposableLambda1(value => OnExpandedChange(value is Java.Lang.Boolean b && b.BooleanValue())),
                null,
                ComposableLambdas.Wrap3(c, inner =>
                    new Icon(Expanded ? Icons.Filled.Close : Icons.Filled.Add,
                             Expanded ? "Close menu" : "Open menu").Render(inner)),
                c));

        var content = ComposableLambdas.Wrap3(composer, (scope, c) =>
        {
            for (int i = 0; i < Items.Count; i++)
            {
                var index = i;
                var (icon, label) = Items[i];
                ComposeBridges.FloatingActionButtonMenuItem(
                    scope,
                    new ComposableLambda0(() => OnItemClick(index)),
                    ComposableLambdas.Wrap2(c, inner => new Text(label).Render(inner)),
                    ComposableLambdas.Wrap2(c, inner => new Icon(icon, null).Render(inner)),
                    null, c);
            }
        });

        ComposeBridges.FloatingActionButtonMenu(Expanded, button, BuildModifier(), content, composer);
    }
}
