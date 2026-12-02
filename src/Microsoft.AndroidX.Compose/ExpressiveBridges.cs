using AndroidX.Compose.Material3;
using AndroidX.Compose.Runtime;
using AndroidX.Compose.UI;
using Kotlin.Jvm.Functions;

namespace AndroidX.Compose;

// JNI bridges for Material 3 Expressive composables (Material3 1.5.0).
// All of them are @ExperimentalMaterial3ExpressiveApi, which the binder
// strips, so they are reached through [ComposeBridge]. They back the
// internal nodes in ExpressiveNodes.cs, which the MAUI backend renders.
internal static partial class ComposeBridges
{
    // WavyProgressIndicatorKt.LinearWavyProgressIndicator-1YwxWKA
    // (determinate). 11 user params; progress always provided.
    [ComposeBridge(
        Class     = "androidx/compose/material3/WavyProgressIndicatorKt",
        JvmName   = "LinearWavyProgressIndicator-1YwxWKA",
        Signature = "(Lkotlin/jvm/functions/Function0;Landroidx/compose/ui/Modifier;JJ" +
                    "Landroidx/compose/ui/graphics/drawscope/Stroke;" +
                    "Landroidx/compose/ui/graphics/drawscope/Stroke;FF" +
                    "Lkotlin/jvm/functions/Function1;FF" +
                    "Landroidx/compose/runtime/Composer;III)V",
        Defaults  = typeof(LinearWavyProgressIndicatorDefault))]
    internal static partial void LinearWavyProgressIndicator(
        IFunction0 progress, IModifier? modifier, Color? color, IComposer composer, int _changed = 0);

    // WavyProgressIndicatorKt.LinearWavyProgressIndicator-hvuEXSk (indeterminate).
    const string WavyIndeterminateSig =
        "(Landroidx/compose/ui/Modifier;JJ" +
        "Landroidx/compose/ui/graphics/drawscope/Stroke;" +
        "Landroidx/compose/ui/graphics/drawscope/Stroke;FFFF" +
        "Landroidx/compose/runtime/Composer;II)V";

    [ComposeBridge(Class = "androidx/compose/material3/WavyProgressIndicatorKt",
        JvmName = "LinearWavyProgressIndicator-hvuEXSk", Signature = WavyIndeterminateSig,
        Defaults = typeof(WavyIndeterminateDefault))]
    internal static partial void LinearWavyProgressIndicatorIndeterminate(
        IModifier? modifier, Color? color, IComposer composer, int _changed = 0);

    // WavyProgressIndicatorKt.CircularWavyProgressIndicator-hvuEXSk (indeterminate).
    [ComposeBridge(Class = "androidx/compose/material3/WavyProgressIndicatorKt",
        JvmName = "CircularWavyProgressIndicator-hvuEXSk", Signature = WavyIndeterminateSig,
        Defaults = typeof(WavyIndeterminateDefault))]
    internal static partial void CircularWavyProgressIndicatorIndeterminate(
        IModifier? modifier, Color? color, IComposer composer, int _changed = 0);

    // WavyProgressIndicatorKt.CircularWavyProgressIndicator-L8eD4gc (determinate).
    [ComposeBridge(
        Class     = "androidx/compose/material3/WavyProgressIndicatorKt",
        JvmName   = "CircularWavyProgressIndicator-L8eD4gc",
        Signature = "(Lkotlin/jvm/functions/Function0;Landroidx/compose/ui/Modifier;JJ" +
                    "Landroidx/compose/ui/graphics/drawscope/Stroke;" +
                    "Landroidx/compose/ui/graphics/drawscope/Stroke;F" +
                    "Lkotlin/jvm/functions/Function1;FF" +
                    "Landroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(CircularWavyDeterminateDefault))]
    internal static partial void CircularWavyProgressIndicator(
        IFunction0 progress, IModifier? modifier, Color? color, IComposer composer, int _changed = 0);

    // LoadingIndicatorKt.LoadingIndicator-cf5BqRc (determinate: the shape
    // morphs with progress instead of on its own).
    [ComposeBridge(
        Class     = "androidx/compose/material3/LoadingIndicatorKt",
        JvmName   = "LoadingIndicator-cf5BqRc",
        Signature = "(Lkotlin/jvm/functions/Function0;Landroidx/compose/ui/Modifier;J" +
                    "Ljava/util/List;Landroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(LoadingIndicatorDeterminateDefault))]
    internal static partial void LoadingIndicatorDeterminate(
        IFunction0 progress, IModifier? modifier, Color? color, IComposer composer, int _changed = 0);

    // LoadingIndicatorKt.ContainedLoadingIndicator-DTcfvLk (indeterminate,
    // drawn on a filled container).
    [ComposeBridge(
        Class     = "androidx/compose/material3/LoadingIndicatorKt",
        JvmName   = "ContainedLoadingIndicator-DTcfvLk",
        Signature = "(Landroidx/compose/ui/Modifier;JJLandroidx/compose/ui/graphics/Shape;" +
                    "Ljava/util/List;Landroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(ContainedLoadingIndicatorDefault))]
    internal static partial void ContainedLoadingIndicator(
        IModifier? modifier, Color? indicatorColor, IComposer composer, int _changed = 0);

    // LoadingIndicatorKt.ContainedLoadingIndicator-Y0xEhic (determinate).
    [ComposeBridge(
        Class     = "androidx/compose/material3/LoadingIndicatorKt",
        JvmName   = "ContainedLoadingIndicator-Y0xEhic",
        Signature = "(Lkotlin/jvm/functions/Function0;Landroidx/compose/ui/Modifier;JJ" +
                    "Landroidx/compose/ui/graphics/Shape;Ljava/util/List;" +
                    "Landroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(ContainedLoadingIndicatorDeterminateDefault))]
    internal static partial void ContainedLoadingIndicatorDeterminate(
        IFunction0 progress, IModifier? modifier, Color? indicatorColor, IComposer composer, int _changed = 0);

    // MaterialShapesKt.toShape(RoundedPolygon, startAngle): a Compose Shape
    // for a MaterialShapes polygon. Extension on RoundedPolygon (receiver is
    // not part of the $default mask). Returns an owned JNI local reference.
    [ComposeBridge(
        Class     = "androidx/compose/material3/MaterialShapesKt",
        JvmName   = "toShape",
        Signature = "(Landroidx/graphics/shapes/RoundedPolygon;I" +
                    "Landroidx/compose/runtime/Composer;II)Landroidx/compose/ui/graphics/Shape;",
        Defaults  = typeof(MaterialShapeToShapeDefault))]
    internal static partial IntPtr MaterialShapeToShapeJvm(IntPtr polygonScope, IComposer composer);

    // ButtonDefaults.shapesFor-8Feqmps(buttonHeight): ButtonShapes sized for
    // the Expressive button heights (XS..XL). Owned JNI local reference.
    [ComposeBridge(
        Class         = "androidx/compose/material3/ButtonDefaults",
        JvmName       = "shapesFor-8Feqmps",
        Signature     = "(FLandroidx/compose/runtime/Composer;I)Landroidx/compose/material3/ButtonShapes;",
        InstanceField = "INSTANCE")]
    internal static partial IntPtr ButtonDefaultsShapesForJvm(float buttonHeight, IComposer composer);

    // ButtonDefaults.shapes(shape, pressedShape): ButtonShapes whose shape
    // morphs to pressedShape while pressed. Instance method on the Kotlin
    // object; returns an owned JNI local reference.
    [ComposeBridge(
        Class         = "androidx/compose/material3/ButtonDefaults",
        JvmName       = "shapes",
        Signature     = "(Landroidx/compose/ui/graphics/Shape;Landroidx/compose/ui/graphics/Shape;" +
                        "Landroidx/compose/runtime/Composer;II)Landroidx/compose/material3/ButtonShapes;",
        InstanceField = "INSTANCE",
        Defaults      = typeof(ButtonShapesDefault))]
    internal static partial IntPtr ButtonDefaultsShapesJvm(Shape? shape, IComposer composer);

    // ButtonKt.Button(onClick, shapes: ButtonShapes, ...) — the Expressive
    // overload with a pressed-shape morph. 10 user params.
    [ComposeBridge(
        Class     = "androidx/compose/material3/ButtonKt",
        JvmName   = "Button",
        Signature = "(Lkotlin/jvm/functions/Function0;Landroidx/compose/material3/ButtonShapes;" +
                    "Landroidx/compose/ui/Modifier;Z" +
                    "Landroidx/compose/material3/ButtonColors;" +
                    "Landroidx/compose/material3/ButtonElevation;" +
                    "Landroidx/compose/foundation/BorderStroke;" +
                    "Landroidx/compose/foundation/layout/PaddingValues;" +
                    "Landroidx/compose/foundation/interaction/MutableInteractionSource;" +
                    "Lkotlin/jvm/functions/Function3;Landroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(ButtonWithShapesDefault))]
    internal static partial void ButtonWithShapes(
        IFunction0 onClick, IntPtr shapes, IModifier? modifier, bool enabled,
        ButtonColors? colors, PaddingValues? contentPadding, IFunction3 content,
        IComposer composer, int _changed = 0);

    // ButtonGroupDefaults.connected{Leading,Middle,Trailing}ButtonShapes:
    // ToggleButtonShapes for buttons in a connected button group. All
    // three shape slots left at their defaults. Owned JNI local refs.
    const string ConnectedShapesSig =
        "(Landroidx/compose/ui/graphics/Shape;Landroidx/compose/ui/graphics/Shape;" +
        "Landroidx/compose/ui/graphics/Shape;Landroidx/compose/runtime/Composer;II)" +
        "Landroidx/compose/material3/ToggleButtonShapes;";

    [ComposeBridge(Class = "androidx/compose/material3/ButtonGroupDefaults",
        JvmName = "connectedLeadingButtonShapes", Signature = ConnectedShapesSig,
        InstanceField = "INSTANCE", Defaults = typeof(ConnectedButtonShapesDefault))]
    internal static partial IntPtr ConnectedLeadingButtonShapesJvm(IComposer composer);

    [ComposeBridge(Class = "androidx/compose/material3/ButtonGroupDefaults",
        JvmName = "connectedMiddleButtonShapes", Signature = ConnectedShapesSig,
        InstanceField = "INSTANCE", Defaults = typeof(ConnectedButtonShapesDefault))]
    internal static partial IntPtr ConnectedMiddleButtonShapesJvm(IComposer composer);

    [ComposeBridge(Class = "androidx/compose/material3/ButtonGroupDefaults",
        JvmName = "connectedTrailingButtonShapes", Signature = ConnectedShapesSig,
        InstanceField = "INSTANCE", Defaults = typeof(ConnectedButtonShapesDefault))]
    internal static partial IntPtr ConnectedTrailingButtonShapesJvm(IComposer composer);

    // ToggleButtonKt.ToggleButton-EwToSPQ. 13 user params.
    [ComposeBridge(
        Class     = "androidx/compose/material3/ToggleButtonKt",
        JvmName   = "ToggleButton-EwToSPQ",
        Signature = "(ZLkotlin/jvm/functions/Function1;Landroidx/compose/ui/Modifier;FZ" +
                    "Lkotlin/jvm/functions/Function2;" +
                    "Landroidx/compose/material3/ToggleButtonShapes;" +
                    "Landroidx/compose/material3/ToggleButtonColors;" +
                    "Landroidx/compose/material3/ToggleButtonElevation;" +
                    "Landroidx/compose/foundation/BorderStroke;" +
                    "Landroidx/compose/foundation/layout/PaddingValues;" +
                    "Landroidx/compose/foundation/interaction/MutableInteractionSource;" +
                    "Lkotlin/jvm/functions/Function3;Landroidx/compose/runtime/Composer;III)V",
        Defaults  = typeof(ToggleButtonDefault))]
    internal static partial void ToggleButton(
        bool @checked, IFunction1 onCheckedChange, IModifier? modifier, bool enabled,
        IntPtr shapes, IFunction3 content, IComposer composer, int _changed = 0);

    // SplitButtonKt.SplitButtonLayout--jt2gSs.
    [ComposeBridge(
        Class     = "androidx/compose/material3/SplitButtonKt",
        JvmName   = "SplitButtonLayout--jt2gSs",
        Signature = "(Lkotlin/jvm/functions/Function2;Lkotlin/jvm/functions/Function2;" +
                    "Landroidx/compose/ui/Modifier;FLandroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(SplitButtonLayoutDefault))]
    internal static partial void SplitButtonLayout(
        IFunction2 leadingButton, IFunction2 trailingButton, IModifier? modifier,
        IComposer composer, int _changed = 0);

    // SplitButtonDefaults.LeadingButton (instance method on the object).
    [ComposeBridge(
        Class         = "androidx/compose/material3/SplitButtonDefaults",
        JvmName       = "LeadingButton",
        Signature     = "(Lkotlin/jvm/functions/Function0;Landroidx/compose/ui/Modifier;Z" +
                        "Landroidx/compose/material3/SplitButtonShapes;" +
                        "Landroidx/compose/material3/ButtonColors;" +
                        "Landroidx/compose/material3/ButtonElevation;" +
                        "Landroidx/compose/foundation/BorderStroke;" +
                        "Landroidx/compose/foundation/layout/PaddingValues;" +
                        "Landroidx/compose/foundation/interaction/MutableInteractionSource;" +
                        "Lkotlin/jvm/functions/Function3;Landroidx/compose/runtime/Composer;III)V",
        InstanceField = "INSTANCE",
        Defaults      = typeof(SplitLeadingButtonDefault))]
    internal static partial void SplitLeadingButton(
        IFunction0 onClick, IModifier? modifier, bool enabled, IFunction3 content,
        IComposer composer, int _changed = 0);

    // SplitButtonDefaults.TrailingButton (checked overload).
    [ComposeBridge(
        Class         = "androidx/compose/material3/SplitButtonDefaults",
        JvmName       = "TrailingButton",
        Signature     = "(ZLkotlin/jvm/functions/Function1;Landroidx/compose/ui/Modifier;Z" +
                        "Landroidx/compose/material3/SplitButtonShapes;" +
                        "Landroidx/compose/material3/ButtonColors;" +
                        "Landroidx/compose/material3/ButtonElevation;" +
                        "Landroidx/compose/foundation/BorderStroke;" +
                        "Landroidx/compose/foundation/layout/PaddingValues;" +
                        "Landroidx/compose/foundation/interaction/MutableInteractionSource;" +
                        "Lkotlin/jvm/functions/Function3;Landroidx/compose/runtime/Composer;III)V",
        InstanceField = "INSTANCE",
        Defaults      = typeof(SplitTrailingButtonDefault))]
    internal static partial void SplitTrailingButton(
        bool @checked, IFunction1 onCheckedChange, IModifier? modifier, bool enabled,
        IFunction3 content, IComposer composer, int _changed = 0);

    // FloatingToolbarKt.HorizontalFloatingToolbar-LJWHXA8. 11 user params.
    [ComposeBridge(
        Class     = "androidx/compose/material3/FloatingToolbarKt",
        JvmName   = "HorizontalFloatingToolbar-LJWHXA8",
        Signature = "(ZLandroidx/compose/ui/Modifier;" +
                    "Landroidx/compose/material3/FloatingToolbarColors;" +
                    "Landroidx/compose/foundation/layout/PaddingValues;" +
                    "Landroidx/compose/material3/FloatingToolbarScrollBehavior;" +
                    "Landroidx/compose/ui/graphics/Shape;" +
                    "Lkotlin/jvm/functions/Function3;Lkotlin/jvm/functions/Function3;FF" +
                    "Lkotlin/jvm/functions/Function3;Landroidx/compose/runtime/Composer;III)V",
        Defaults  = typeof(HorizontalFloatingToolbarDefault))]
    internal static partial void HorizontalFloatingToolbar(
        bool expanded, IModifier? modifier, IFunction3 content, IComposer composer, int _changed = 0);

    // FloatingActionButtonMenuKt.FloatingActionButtonMenu.
    [ComposeBridge(
        Class     = "androidx/compose/material3/FloatingActionButtonMenuKt",
        JvmName   = "FloatingActionButtonMenu",
        Signature = "(ZLkotlin/jvm/functions/Function2;Landroidx/compose/ui/Modifier;" +
                    "Landroidx/compose/ui/Alignment$Horizontal;Lkotlin/jvm/functions/Function3;" +
                    "Landroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(FloatingActionButtonMenuDefault))]
    internal static partial void FloatingActionButtonMenu(
        bool expanded, IFunction2 button, IModifier? modifier, IFunction3 content,
        IComposer composer, int _changed = 0);

    // FloatingActionButtonMenuKt.ToggleFloatingActionButton.
    [ComposeBridge(
        Class     = "androidx/compose/material3/FloatingActionButtonMenuKt",
        JvmName   = "ToggleFloatingActionButton",
        Signature = "(ZLkotlin/jvm/functions/Function1;Landroidx/compose/ui/Modifier;" +
                    "Lkotlin/jvm/functions/Function1;Landroidx/compose/ui/Alignment;" +
                    "Lkotlin/jvm/functions/Function1;Lkotlin/jvm/functions/Function1;" +
                    "Lkotlin/jvm/functions/Function3;Landroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(ToggleFloatingActionButtonDefault))]
    internal static partial void ToggleFloatingActionButton(
        bool @checked, IFunction1 onCheckedChange, IModifier? modifier, IFunction3 content,
        IComposer composer, int _changed = 0);

    // FloatingActionButtonMenuKt.FloatingActionButtonMenuItem-WMdw5o4:
    // extension on FloatingActionButtonMenuScope (receiver is not part of
    // the $default mask).
    [ComposeBridge(
        Class     = "androidx/compose/material3/FloatingActionButtonMenuKt",
        JvmName   = "FloatingActionButtonMenuItem-WMdw5o4",
        Signature = "(Landroidx/compose/material3/FloatingActionButtonMenuScope;" +
                    "Lkotlin/jvm/functions/Function0;Lkotlin/jvm/functions/Function2;" +
                    "Lkotlin/jvm/functions/Function2;Landroidx/compose/ui/Modifier;JJ" +
                    "Landroidx/compose/runtime/Composer;II)V",
        Defaults  = typeof(FloatingActionButtonMenuItemDefault))]
    internal static partial void FloatingActionButtonMenuItem(
        IntPtr menuScope, IFunction0 onClick, IFunction2 text, IFunction2 icon,
        IModifier? modifier, IComposer composer, int _changed = 0);
}
