# Temporary until the selected Android SDK includes dotnet/android#12828.
# The native GC bridge constructs this peer and invokes these methods via JNI.
-keep class mono.android.GCUserPeer {
    <init>();
    public void monodroidAddReference(java.lang.Object);
    public void monodroidClearReferences();
}

# JNI constructs this adapter; Compose calls its suspend interface method.
-keep class net.compose.PointerInputEventHandlerImpl {
    public <init>(kotlin.jvm.functions.Function2);
    public java.lang.Object invoke(androidx.compose.ui.input.pointer.PointerInputScope, kotlin.coroutines.Continuation);
}

# JNI selects this factory; Java reachability retains its SAM implementation.
-keep class composenet.compose.MeasurePolicyFactory {
    static androidx.compose.ui.layout.MeasurePolicy create(kotlin.jvm.functions.Function3);
    static long maxIntrinsicSize(androidx.compose.ui.layout.IntrinsicMeasurable, int, int, int, int);
}

# The generated JNI bridge and read-only Runtime 1.11.3 compatibility query.
-keep class composenet.compose.SharedStateLifetime {
    static boolean isLive(androidx.compose.runtime.CompositionImpl, java.lang.Object, androidx.compose.runtime.RecomposeScopeImpl, java.util.concurrent.atomic.AtomicReference, java.util.concurrent.atomic.AtomicReference, androidx.compose.runtime.CompositionImpl);
    static int dependencyCount();
    static java.util.concurrent.atomic.AtomicReference pausedOrigin(androidx.compose.runtime.CompositionImpl);
}
-keepnames class androidx.compose.runtime.RecomposeScopeImpl
# These declarations are reflected eagerly, even for an uninstantiated backend.
# R8 full mode can discard instance fields under keepclassmembers alone.
# Keep the declaring classes and only the named fields, not all their members.
-keep class androidx.compose.runtime.CompositionImpl {
    java.lang.Object lock;
    androidx.compose.runtime.Changes changes;
    androidx.compose.runtime.Changes lateChanges;
    androidx.compose.runtime.PausedCompositionImpl pendingPausedComposition;
}
-keep class androidx.compose.runtime.PausedCompositionImpl {
    java.util.concurrent.atomic.AtomicReference state;
}
-keep class androidx.compose.runtime.GapComposer {
    *** changeListWriter;
}
-keep class androidx.compose.runtime.LinkComposer {
    *** changeListWriter;
}
-keep class androidx.compose.runtime.composer.*.changelist.ComposerChangeListWriter {
    *** changeList;
}
-keep class androidx.compose.runtime.composer.*.changelist.ChangeList {
    *** operations;
}
-keepnames class androidx.compose.runtime.composer.*.changelist.Operation$Remember
-keepnames class androidx.compose.runtime.composer.*.changelist.Operation$UpdateValue
-keepnames class androidx.compose.runtime.composer.*.changelist.Operation$UpdateAnchoredValue
-keepnames class androidx.compose.runtime.composer.*.changelist.Operation$UpdateValueRelative
-keepnames class androidx.compose.runtime.composer.*.changelist.Operation$AppendValue
-keepnames class androidx.compose.runtime.composer.*.changelist.Operation$ApplyChangeList

# Hand-written JNI lookups (see docs/manual-jni.md). Generated bridges are
# covered by Microsoft.AndroidX.Compose.Bridges.pro. R8 keeps class names
# (proguard_xamarin.cfg) but removes members only JNI calls.
-keep class androidx.compose.material3.ColorSchemeKt {
    androidx.compose.material3.ColorScheme lightColorScheme-_VG5OTI$default(...);
    androidx.compose.material3.ColorScheme darkColorScheme-_VG5OTI$default(...);
}
-keep class androidx.compose.material3.Typography {
    <init>(androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, androidx.compose.ui.text.TextStyle, int, kotlin.jvm.internal.DefaultConstructorMarker);
}
-keep class androidx.compose.material3.Shapes {
    <init>(androidx.compose.foundation.shape.CornerBasedShape, androidx.compose.foundation.shape.CornerBasedShape, androidx.compose.foundation.shape.CornerBasedShape, androidx.compose.foundation.shape.CornerBasedShape, androidx.compose.foundation.shape.CornerBasedShape, int, kotlin.jvm.internal.DefaultConstructorMarker);
}
-keep class androidx.compose.material3.MaterialShapes {
    androidx.compose.material3.MaterialShapes$Companion Companion;
}
-keep class androidx.compose.material3.MaterialShapes$Companion {
    androidx.graphics.shapes.RoundedPolygon get*();
}
-keep class androidx.compose.material3.ExposedDropdownMenuBoxScope {
    void ExposedDropdownMenu-vNxi1II(boolean, kotlin.jvm.functions.Function0, androidx.compose.ui.Modifier, androidx.compose.foundation.ScrollState, boolean, androidx.compose.ui.graphics.Shape, long, float, float, androidx.compose.foundation.BorderStroke, kotlin.jvm.functions.Function3, androidx.compose.runtime.Composer, int, int, int);
}
-keep class androidx.compose.ui.platform.AndroidUiDispatcher {
    androidx.compose.ui.platform.AndroidUiDispatcher$Companion Companion;
}
-keep class androidx.compose.ui.platform.AndroidUiDispatcher$Companion {
    kotlin.coroutines.CoroutineContext getMain();
}
-keep class androidx.compose.runtime.saveable.SaverKt {
    androidx.compose.runtime.saveable.Saver autoSaver();
}
-keep class androidx.compose.runtime.saveable.RememberSaveableKt {
    java.lang.Object rememberSaveable(java.lang.Object[], kotlin.jvm.functions.Function0, androidx.compose.runtime.Composer, int);
    androidx.compose.runtime.MutableState rememberSaveable(java.lang.Object[], androidx.compose.runtime.saveable.Saver, kotlin.jvm.functions.Function0, androidx.compose.runtime.Composer, int);
}
-keep class kotlin.ResultKt {
    java.lang.Object createFailure(java.lang.Throwable);
}
-keep class kotlin.Result$Failure {
    java.lang.Throwable exception;
}
-keep class androidx.compose.ui.text.input.TextFieldValue {
    <init>(java.lang.String, long, androidx.compose.ui.text.TextRange, int, kotlin.jvm.internal.DefaultConstructorMarker);
}
-keep class androidx.compose.ui.text.TextStyle { androidx.compose.ui.text.TextStyle$Companion Companion; }
-keep class androidx.compose.ui.text.input.ImeAction { androidx.compose.ui.text.input.ImeAction$Companion Companion; }
-keep class androidx.compose.ui.text.input.KeyboardType { androidx.compose.ui.text.input.KeyboardType$Companion Companion; }
-keep class androidx.compose.foundation.text.KeyboardOptions { androidx.compose.foundation.text.KeyboardOptions$Companion Companion; }
-keep class androidx.compose.ui.graphics.Brush { androidx.compose.ui.graphics.Brush$Companion Companion; }
-keep class androidx.compose.ui.Modifier { androidx.compose.ui.Modifier$Companion Companion; }
-keep class androidx.compose.ui.geometry.Offset { long unbox-impl(); }
-keep class androidx.compose.ui.input.pointer.SuspendingPointerInputFilterKt {
    androidx.compose.ui.Modifier pointerInput(androidx.compose.ui.Modifier, java.lang.Object, androidx.compose.ui.input.pointer.PointerInputEventHandler);
}
-keep class androidx.navigation.compose.NavHostControllerKt {
    androidx.navigation.NavHostController rememberNavController(androidx.navigation.Navigator[], androidx.compose.runtime.Composer, int);
}
-keep class androidx.compose.foundation.layout.BoxScope {
    androidx.compose.ui.Modifier align(androidx.compose.ui.Modifier, androidx.compose.ui.Alignment);
    androidx.compose.ui.Modifier matchParentSize(androidx.compose.ui.Modifier);
}
-keep class androidx.compose.foundation.layout.RowScope {
    androidx.compose.ui.Modifier align(androidx.compose.ui.Modifier, androidx.compose.ui.Alignment$Vertical);
}
-keep class androidx.compose.foundation.layout.ColumnScope {
    androidx.compose.ui.Modifier align(androidx.compose.ui.Modifier, androidx.compose.ui.Alignment$Horizontal);
}
-keep class androidx.compose.ui.layout.Measurable { androidx.compose.ui.layout.Placeable measure-BRTryo0(long); }
-keep class androidx.compose.ui.layout.MeasureScope {
    androidx.compose.ui.layout.MeasureResult layout(int, int, java.util.Map, kotlin.jvm.functions.Function1);
}
-keep class androidx.compose.ui.unit.Density {
    float getDensity();
}
# Looked up on Density, declared on its parent interface.
-keep class androidx.compose.ui.unit.FontScaling {
    float getFontScale();
}
-keep class androidx.compose.ui.layout.Placeable$PlacementScope {
    void place(androidx.compose.ui.layout.Placeable, int, int, float);
    void placeRelative(androidx.compose.ui.layout.Placeable, int, int, float);
}
