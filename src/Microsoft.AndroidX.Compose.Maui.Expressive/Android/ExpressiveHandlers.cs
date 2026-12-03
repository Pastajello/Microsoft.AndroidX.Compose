#if ANDROID
using AndroidX.Compose;
using AndroidX.Compose.Runtime;
using AndroidX.Compose.UI.Graphics.Vector;
using Microsoft.AndroidX.Compose.Maui.Platform;
using Microsoft.Maui.Handlers;
using ComposeBox = AndroidX.Compose.Box;
using ComposeIcon = AndroidX.Compose.Icon;
using ComposeModifier = AndroidX.Compose.Modifier;
using ComposeText = AndroidX.Compose.Text;

namespace Microsoft.AndroidX.Compose.Maui.Expressive;

// Android handlers that render the Expressive MAUI controls through the
// Material 3 Expressive Compose nodes (Material3 1.5.0). Registered by
// UseMaterial3Expressive(); without it the controls render their
// cross-platform fallback content.

static class ExpressiveIcons
{
    /// <summary>Maps an item name to a Material filled icon; unknown names get a generic icon.</summary>
    internal static ImageVector Resolve(string name) => name.Trim().ToLowerInvariant() switch
    {
        "add"       => Icons.Filled.Add,
        "check"     => Icons.Filled.Check,
        "close"     => Icons.Filled.Close,
        "delete"    => Icons.Filled.Delete,
        "edit"      => Icons.Filled.Edit,
        "email"     => Icons.Filled.Email,
        "favorite"  => Icons.Filled.Favorite,
        "home"      => Icons.Filled.Home,
        "menu"      => Icons.Filled.Menu,
        "more"      => Icons.Filled.MoreVert,
        "person"    => Icons.Filled.Person,
        "search"    => Icons.Filled.Search,
        "settings"  => Icons.Filled.Settings,
        "share"     => Icons.Filled.Share,
        _           => Icons.Filled.Star,
    };
}

/// <summary>Base for the Expressive control handlers: re-renders on any mapped property change.</summary>
abstract class ExpressiveHandler<TView> : ComposeElementHandler<TView>
    where TView : View
{
    readonly MutableState<int> _version = new(0);

    protected ExpressiveHandler(IPropertyMapper mapper) : base(mapper) { }

    /// <summary>Invalidates the composition so <see cref="BuildNode"/> runs again.</summary>
    protected void Invalidate() => _version.Value++;

    /// <summary>Reads the invalidation state and returns the virtual view.</summary>
    protected TView Track()
    {
        SubscribeToViewProperties();
        _ = _version.Value;
        return VirtualView ?? throw new InvalidOperationException($"VirtualView not set on {GetType().Name}.");
    }

    /// <summary>Gesture, semantics and view-property modifiers for the root node.</summary>
    protected ComposeModifier Outer(TView view, ComposeModifier start) =>
        start.ApplyViewProperties(view).ApplyGestures(view, MauiContext).ApplySemantics(view);
}

sealed class ButtonGroupHandler : ExpressiveHandler<ButtonGroup>
{
    static readonly IPropertyMapper<ButtonGroup, ButtonGroupHandler> Mapper =
        new PropertyMapper<ButtonGroup, ButtonGroupHandler>(ViewHandler.ViewMapper)
        {
            [nameof(ButtonGroup.Items)]         = static (h, _) => h.Invalidate(),
            [nameof(ButtonGroup.SelectedIndex)] = static (h, _) => h.Invalidate(),
        };

    public ButtonGroupHandler() : base(Mapper) { }

    public override ComposableNode BuildNode(IComposer composer)
    {
        var view = Track();
        var items = view.Items;
        var row = new Row(horizontalArrangement: Arrangement.SpacedBy(new Dp(2)));
        for (int i = 0; i < items.Count; i++)
        {
            var index = i;
            var position = i == 0
                ? ConnectedButtonPosition.Leading
                : i == items.Count - 1 ? ConnectedButtonPosition.Trailing : ConnectedButtonPosition.Middle;
            var button = new ConnectedToggleButton(
                i == view.SelectedIndex,
                isChecked =>
                {
                    // Single selection: a tap selects; unchecking the selected item is ignored.
                    if (isChecked)
                        view.SelectedIndex = index;
                },
                position)
            {
                // Share the width in proportion to the label so longer labels
                // keep to one line (equal weights wrapped "Expressive").
                Modifier = ComposeModifier.Weight(items[i].Length + 4f),
            };
            button.Add(new ComposeText(items[i]));
            row.Add(button);
        }
        row.PrependModifier(Outer(view, ComposeModifier.FillMaxWidth()));
        return row;
    }
}

sealed class SplitButtonHandler : ExpressiveHandler<SplitButton>
{
    static readonly IPropertyMapper<SplitButton, SplitButtonHandler> Mapper =
        new PropertyMapper<SplitButton, SplitButtonHandler>(ViewHandler.ViewMapper)
        {
            [nameof(SplitButton.Text)]      = static (h, _) => h.Invalidate(),
            [nameof(SplitButton.MenuItems)] = static (h, _) => h.Invalidate(),
        };

    readonly MutableState<bool> _menuOpen = new(false);

    public SplitButtonHandler() : base(Mapper) { }

    public override ComposableNode BuildNode(IComposer composer)
    {
        var view = Track();
        var open = _menuOpen.Value;
        var menu = new DropdownMenu(expanded: open, onDismissRequest: () => _menuOpen.Value = false);
        for (int i = 0; i < view.MenuItems.Count; i++)
        {
            var index = i;
            menu.Add(new DropdownMenuItem(
                text: new ComposeText(view.MenuItems[i]),
                onClick: () =>
                {
                    _menuOpen.Value = false;
                    view.SendMenuItemSelected(index);
                }));
        }

        var box = new ComposeBox
        {
            new SplitButtonNode
            {
                Text            = view.Text,
                OnClick         = view.SendClicked,
                Checked         = open,
                OnCheckedChange = isChecked => _menuOpen.Value = isChecked,
                Enabled         = view.IsEnabled,
            },
            menu,
        };
        box.PrependModifier(Outer(view, ComposeModifier.Companion));
        return box;
    }
}

sealed class FloatingToolbarHandler : ExpressiveHandler<FloatingToolbar>
{
    static readonly IPropertyMapper<FloatingToolbar, FloatingToolbarHandler> Mapper =
        new PropertyMapper<FloatingToolbar, FloatingToolbarHandler>(ViewHandler.ViewMapper)
        {
            [nameof(FloatingToolbar.Items)] = static (h, _) => h.Invalidate(),
        };

    public FloatingToolbarHandler() : base(Mapper) { }

    public override ComposableNode BuildNode(IComposer composer)
    {
        var view = Track();
        var toolbar = new FloatingToolbarNode();
        for (int i = 0; i < view.Items.Count; i++)
        {
            var index = i;
            var name = view.Items[i];
            toolbar.Add(new IconButton(onClick: () => view.SendItemClicked(index))
            {
                new ComposeIcon(ExpressiveIcons.Resolve(name), name),
            });
        }
        // Centered in a full-width row: the backend's stack layouts pick one
        // cross-axis alignment for all children, so the control positions itself.
        var row = new Row(horizontalArrangement: Arrangement.Center) { toolbar };
        row.PrependModifier(Outer(view, ComposeModifier.FillMaxWidth()));
        return row;
    }
}

sealed class LoadingIndicatorHandler : ExpressiveHandler<LoadingIndicator>
{
    static readonly IPropertyMapper<LoadingIndicator, LoadingIndicatorHandler> Mapper =
        new PropertyMapper<LoadingIndicator, LoadingIndicatorHandler>(ViewHandler.ViewMapper)
        {
            [nameof(LoadingIndicator.Progress)]    = static (h, _) => h.Invalidate(),
            [nameof(LoadingIndicator.IsContained)] = static (h, _) => h.Invalidate(),
            [nameof(LoadingIndicator.IsRunning)]   = static (h, _) => h.Invalidate(),
            [nameof(LoadingIndicator.Color)]       = static (h, _) => h.Invalidate(),
        };

    public LoadingIndicatorHandler() : base(Mapper) { }

    public override ComposableNode BuildNode(IComposer composer)
    {
        var view = Track();
        var outer = Outer(view, ComposeModifier.Companion);
        if (!view.IsRunning)
            return new ComposeBox { Modifier = outer };
        var node = new ExpressiveLoadingIndicator
        {
            Progress  = view.Progress < 0 ? null : (float)Math.Clamp(view.Progress, 0, 1),
            Contained = view.IsContained,
            Color     = ExpressiveColors.ToCompose(view.Color),
        };
        node.PrependModifier(outer);
        return node;
    }
}

sealed class WavyProgressIndicatorHandler : ExpressiveHandler<WavyProgressIndicator>
{
    static readonly IPropertyMapper<WavyProgressIndicator, WavyProgressIndicatorHandler> Mapper =
        new PropertyMapper<WavyProgressIndicator, WavyProgressIndicatorHandler>(ViewHandler.ViewMapper)
        {
            [nameof(WavyProgressIndicator.Progress)]   = static (h, _) => h.Invalidate(),
            [nameof(WavyProgressIndicator.IsCircular)] = static (h, _) => h.Invalidate(),
            [nameof(WavyProgressIndicator.Color)]      = static (h, _) => h.Invalidate(),
        };

    public WavyProgressIndicatorHandler() : base(Mapper) { }

    public override ComposableNode BuildNode(IComposer composer)
    {
        var view = Track();
        var node = new ExpressiveWavyProgress
        {
            Progress = view.Progress < 0 ? null : (float)Math.Clamp(view.Progress, 0, 1),
            Circular = view.IsCircular,
            Color    = ExpressiveColors.ToCompose(view.Color),
        };
        node.PrependModifier(Outer(view, view.IsCircular ? ComposeModifier.Companion : ComposeModifier.FillMaxWidth()));
        return node;
    }
}

static class ExpressiveColors
{
    internal static global::AndroidX.Compose.Color? ToCompose(Microsoft.Maui.Graphics.Color? color)
    {
        if (color is null)
            return null;
        color.ToRgba(out byte r, out byte g, out byte b, out byte a);
        return global::AndroidX.Compose.Color.FromArgb(a, r, g, b);
    }
}

sealed class FabMenuHandler : ExpressiveHandler<FabMenu>
{
    static readonly IPropertyMapper<FabMenu, FabMenuHandler> Mapper =
        new PropertyMapper<FabMenu, FabMenuHandler>(ViewHandler.ViewMapper)
        {
            [nameof(FabMenu.Items)]      = static (h, _) => h.Invalidate(),
            [nameof(FabMenu.IsExpanded)] = static (h, _) => h.Invalidate(),
        };

    // FloatingActionButtonMenu's intrinsic height is ~32767 px; the MAUI
    // layout would give it that frame (see MeasuredIntrinsics).
    readonly MeasuredIntrinsics.Cache _size = new();

    public FabMenuHandler() : base(Mapper) { }

    public override ComposableNode BuildNode(IComposer composer)
    {
        var view = Track();
        var node = new FabMenuNode
        {
            Expanded         = view.IsExpanded,
            OnExpandedChange = expanded => view.IsExpanded = expanded,
            Items            = [.. view.Items.Select(name => (ExpressiveIcons.Resolve(name), name))],
            OnItemClick      = index =>
            {
                view.IsExpanded = false;
                view.SendItemSelected(index);
            },
        };
        // End-aligned in a full-width row, like a FAB (see FloatingToolbarHandler).
        var row = new Row(horizontalArrangement: Arrangement.End) { MeasuredIntrinsics.Wrap(node, _size) };
        row.PrependModifier(Outer(view, ComposeModifier.FillMaxWidth()));
        return row;
    }
}
#endif
